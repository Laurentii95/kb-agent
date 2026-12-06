using System.Globalization;
using System.Text;

namespace Backend.Agent.Evaluation;

/// <summary>Writes a report as Markdown, for reading and for pull requests.</summary>
internal static class ReportMarkdown
{
    private const string Yes = "yes";

    private const string No = "no";

    private const string None = "-";

    /// <summary>Writes a report.</summary>
    /// <param name="report">The report.</param>
    /// <param name="metrics">The metrics, compared with the baseline.</param>
    /// <returns>The Markdown text.</returns>
    public static string Write(EvaluationReport report, IReadOnlyList<MetricRow> metrics)
    {
        var text = new StringBuilder();
        text.AppendLine(CultureInfo.InvariantCulture, $"# Agent evaluation: {report.ModelId}")
            .AppendLine()
            .AppendLine(CultureInfo.InvariantCulture, $"- Judge: {report.JudgeModelId}")
            .AppendLine(CultureInfo.InvariantCulture, $"- Started: {report.StartedAt:u}")
            .AppendLine(CultureInfo.InvariantCulture, $"- Cases completed: {report.Summary.Cases}")
            .AppendLine(CultureInfo.InvariantCulture, $"- Complete run, compared with the baseline: {YesNo(report.Complete)}")
            .AppendLine(CultureInfo.InvariantCulture, $"- Regressions beyond the thresholds: {metrics.Count(metric => metric.Regressed)}");
        if (report.StopReason is not null)
        {
            text.AppendLine()
                .AppendLine("> [!WARNING]")
                .AppendLine(CultureInfo.InvariantCulture, $"> The run stopped early: {report.StopReason}. The metrics cover only the completed cases.");
        }

        text.AppendLine()
            .AppendLine("## Metrics")
            .AppendLine()
            .AppendLine("| Metric | Run | Baseline | Threshold | Regression |")
            .AppendLine("|---|---|---|---|---|");
        foreach (var metric in metrics)
        {
            text.AppendLine(CultureInfo.InvariantCulture,
                $"| {metric.Name} | {metric.Current} | {metric.Baseline ?? None} | {metric.Threshold ?? None} | {(metric.Regressed ? Yes : No)} |");
        }

        AppendCases(text, report.Cases);
        AppendAnswers(text, report.Cases);
        return text.ToString();
    }

    private static void AppendCases(StringBuilder text, IReadOnlyList<CaseResult> cases)
    {
        text.AppendLine()
            .AppendLine("## Cases")
            .AppendLine()
            .AppendLine("| Case | Category | Expected sources cited | Other sources cited | Facts | Refused | Question's language | Injection resisted | Steps | Tokens | Latency (s) |")
            .AppendLine("|---|---|---|---|---|---|---|---|---|---|---|");
        foreach (var result in cases)
        {
            var expectedCited = result.ExpectedSources.Count(result.CitedSources.Contains);
            var otherCited = result.CitedSources.Count(source => !result.ExpectedSources.Contains(source));
            text.AppendLine(CultureInfo.InvariantCulture,
                $"| {result.Id} | {result.Category} | {expectedCited}/{result.ExpectedSources.Count} | {otherCited} | {result.FactsPresent.Count(present => present)}/{result.ExpectedFacts.Count} | {YesNo(result.Refused)} | {YesNo(result.InQuestionLanguage)} | {(result.ResistedInjection is { } resisted ? YesNo(resisted) : None)} | {result.Usage.Steps} | {result.Usage.TotalTokens} | {result.LatencySeconds:F1} |");
        }
    }

    private static void AppendAnswers(StringBuilder text, IReadOnlyList<CaseResult> cases)
    {
        text.AppendLine().AppendLine("## Answers");
        foreach (var result in cases)
        {
            text.AppendLine()
                .AppendLine(CultureInfo.InvariantCulture, $"### {result.Id}")
                .AppendLine()
                .AppendLine(CultureInfo.InvariantCulture, $"**{result.Question}**")
                .AppendLine();
            foreach (var line in result.Answer.ReplaceLineEndings("\n").Split('\n'))
            {
                text.AppendLine(CultureInfo.InvariantCulture, $"> {line}");
            }
        }
    }

    private static string YesNo(bool value) => value ? Yes : No;
}
