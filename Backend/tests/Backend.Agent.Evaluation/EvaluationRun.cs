using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Backend.Agent.Evaluation;

/// <summary>Runs the evaluation: ingests the corpus, runs the cases, writes the report and compares it with the baseline.</summary>
internal sealed partial class EvaluationRun
{
    private const string ReportTimeFormat = "yyyyMMdd-HHmmss";

    private readonly IServiceScopeFactory _scopeFactory;

    private readonly EvaluationRunner _runner;

    private readonly TimeProvider _timeProvider;

    private readonly ILogger<EvaluationRun> _logger;

    private readonly EvaluationOptions _options;

    public EvaluationRun(
        IServiceScopeFactory scopeFactory,
        EvaluationRunner runner,
        TimeProvider timeProvider,
        ILogger<EvaluationRun> logger,
        IOptions<EvaluationOptions> options)
    {
        _scopeFactory = scopeFactory;
        _runner = runner;
        _timeProvider = timeProvider;
        _logger = logger;
        _options = options.Value;
    }

    /// <summary>
    /// Runs the evaluation once and writes its report, also when it stops early; replaces the baseline of the model when
    /// asked to and every case completed.
    /// </summary>
    /// <param name="cancellationToken">Cancels the run; the report of the completed cases is still written.</param>
    /// <returns>A task completed once the report is written.</returns>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var startedAt = _timeProvider.GetUtcNow();
        if (!Directory.Exists(EvaluationPaths.Data))
        {
            throw new InvalidOperationException(
                $"The corpus and the cases are missing from {EvaluationPaths.Data}: initialize the .claude/project-rules submodule.");
        }

        var corpus = await CorpusFiles.ReadAsync(EvaluationPaths.Corpus, cancellationToken);
        var cases = await EvaluationCases.ReadAsync(EvaluationPaths.Cases, corpus, cancellationToken);
        var selected = EvaluationCases.Select(cases, _options.CaseIds);
        await PrepareAsync(corpus, cancellationToken);
        LogCorpusReady(corpus.Count, selected.Count, _options.ModelId);

        var outcome = await _runner.RunAsync(selected, cancellationToken);
        if (outcome.Results.Count == 0)
        {
            throw new InvalidOperationException($"No case completed: {outcome.StopReason}.");
        }

        var complete = outcome.StopReason is null && selected.Count == cases.Count;
        var report = new EvaluationReport(
            _options.ModelId, _options.JudgeModelId, startedAt, complete, outcome.StopReason, EvaluationSummary.Of(outcome.Results), outcome.Results);
        var baseline = complete ? await ReportFiles.ReadBaselineAsync(_options.ModelId, CancellationToken.None) : null;
        var metrics = MetricRows.Of(report.Summary, baseline?.Summary);
        var path = await ReportFiles.WriteAsync(
            report, metrics, EvaluationPaths.Reports, $"{_options.ModelId}-{startedAt.ToString(ReportTimeFormat, null)}", CancellationToken.None);
        LogReportWritten(path, metrics.Count(metric => metric.Regressed));

        if (_options.AcceptBaseline && !complete)
        {
            LogBaselineRefused();
        }
        else if (_options.AcceptBaseline)
        {
            LogBaselineAccepted(await ReportFiles.WriteAsync(report, metrics, EvaluationPaths.Baselines, _options.ModelId, CancellationToken.None));
        }
    }

    private async Task PrepareAsync(IReadOnlyList<CorpusDocument> corpus, CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<EvaluationWorkspace>().PrepareAsync(corpus, cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Corpus of {DocumentCount} documents ingested; running {CaseCount} cases on {ModelId}")]
    private partial void LogCorpusReady(int documentCount, int caseCount, string modelId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Report written to {Path}, with {RegressionCount} regressions beyond the thresholds")]
    private partial void LogReportWritten(string path, int regressionCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Baseline not accepted: the run stopped before its last case")]
    private partial void LogBaselineRefused();

    [LoggerMessage(Level = LogLevel.Information, Message = "Baseline accepted: {Path}")]
    private partial void LogBaselineAccepted(string path);
}
