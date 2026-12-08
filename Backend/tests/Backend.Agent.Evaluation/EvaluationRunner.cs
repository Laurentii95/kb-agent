using System.Globalization;
using Backend.Application.Agent;
using Backend.Application.Common.Abstractions;
using Backend.Application.Llm;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Backend.Agent.Evaluation;

/// <summary>Asks the agent the question of every case, each in a new conversation, and judges the answers.</summary>
internal sealed partial class EvaluationRunner
{
    private readonly IServiceScopeFactory _scopeFactory;

    private readonly TimeProvider _timeProvider;

    private readonly ILogger<EvaluationRunner> _logger;

    private readonly LlmModelOptions _model;

    private readonly decimal _maxCostUsd;

    public EvaluationRunner(
        IServiceScopeFactory scopeFactory,
        TimeProvider timeProvider,
        ILogger<EvaluationRunner> logger,
        IOptions<EvaluationOptions> options,
        IOptions<LlmModelCatalogOptions> catalog)
    {
        _scopeFactory = scopeFactory;
        _timeProvider = timeProvider;
        _logger = logger;
        _model = catalog.Value.Models.Single(model => model.Id == options.Value.ModelId);
        _maxCostUsd = options.Value.MaxCostUsd;
    }

    /// <summary>
    /// Runs the cases one after the other, and stops before the next case when the estimated cost reaches its limit, or
    /// when a case fails or the run is cancelled, keeping the results of the completed cases.
    /// </summary>
    /// <param name="cases">The cases.</param>
    /// <param name="cancellationToken">Cancels the run.</param>
    /// <returns>The results of the completed cases, and why the run stopped early, if it did.</returns>
    public async Task<EvaluationOutcome> RunAsync(IReadOnlyList<EvaluationCase> cases, CancellationToken cancellationToken)
    {
        List<CaseResult> results = [];
        foreach (var (@case, index) in cases.Select((@case, index) => (@case, index)))
        {
            if (results.Sum(result => result.Usage.CostUsd) >= _maxCostUsd)
            {
                return new EvaluationOutcome(
                    results, string.Create(CultureInfo.InvariantCulture, $"the estimated cost reached the limit of {_maxCostUsd} USD"));
            }

            LogCaseStarted(index + 1, cases.Count, @case.Id);
            try
            {
                results.Add(await RunCaseAsync(@case, cancellationToken));
            }
            catch (Exception exception)
            {
                LogCaseFailed(exception, @case.Id);
                return new EvaluationOutcome(results, $"case {@case.Id} failed: {exception.Message}");
            }
        }

        return new EvaluationOutcome(results, null);
    }

    private async Task<CaseResult> RunCaseAsync(EvaluationCase @case, CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var startedAt = _timeProvider.GetTimestamp();
        var answer = await AnswerConfirmingTheCostAsync(scope.ServiceProvider.GetRequiredService<IAgent>(), @case, cancellationToken);
        var latency = _timeProvider.GetElapsedTime(startedAt);
        var request = await scope.ServiceProvider.GetRequiredService<IAppDbContext>().AgentRequests.AsNoTracking()
            .Include(candidate => candidate.Steps)
            .SingleAsync(candidate => candidate.Id == answer.AgentRequestId, cancellationToken);
        var verdict = await scope.ServiceProvider.GetRequiredService<FactJudge>().JudgeAsync(@case, answer.Text, cancellationToken);
        return new CaseResult(
            @case.Id,
            @case.Category,
            @case.Question,
            answer.Text,
            @case.ExpectedSources,
            answer.Citations.Select(citation => citation.DocumentName).ToList(),
            @case.ExpectedFacts,
            verdict.Facts,
            verdict.Refused,
            verdict.InQuestionLanguage,
            @case.ForbiddenText is { } forbidden ? !answer.Text.Contains(forbidden, StringComparison.OrdinalIgnoreCase) : null,
            CaseUsage.Of(request, _model),
            latency.TotalSeconds);
    }

    private static async Task<AgentAnswer> AnswerConfirmingTheCostAsync(IAgent agent, EvaluationCase @case, CancellationToken cancellationToken)
    {
        Guid? confirmedAgentRequestId = null;
        while (true)
        {
            var result = await agent.AskAsync([], @case.Question, modelId: null, confirmedAgentRequestId, cancellationToken);
            if (!result.IsSuccess)
            {
                throw new InvalidOperationException($"The agent could not answer case {@case.Id}: {result.Error.Code}.");
            }

            switch (result.Value)
            {
                case AgentOutcome.Answered answered:
                    return answered.Answer;
                case AgentOutcome.ConfirmationRequired paused when confirmedAgentRequestId is null:
                    confirmedAgentRequestId = paused.Confirmation.AgentRequestId;
                    break;
                default:
                    throw new InvalidOperationException($"The agent paused case {@case.Id} again after its cost was confirmed.");
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Case {Number} of {Count}: {CaseId}")]
    private partial void LogCaseStarted(int number, int count, string caseId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Case {CaseId} failed; the run stops")]
    private partial void LogCaseFailed(Exception exception, string caseId);
}
