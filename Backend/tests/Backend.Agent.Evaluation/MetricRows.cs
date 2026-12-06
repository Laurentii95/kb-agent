using System.Globalization;

namespace Backend.Agent.Evaluation;

/// <summary>Compares the metrics of a run with those of the baseline.</summary>
internal static class MetricRows
{
    private const int Precision = 6;

    /// <summary>Lists every metric of a run, compared with the baseline when there is one.</summary>
    /// <param name="current">The metrics of the run.</param>
    /// <param name="baseline">The metrics of the baseline; none when the model has no baseline yet.</param>
    /// <returns>The metrics, in the order of the report.</returns>
    public static IReadOnlyList<MetricRow> Of(EvaluationSummary current, EvaluationSummary? baseline) =>
    [
        Share("Source precision", current.SourcePrecision, baseline?.SourcePrecision, EvaluationThresholds.SourcePrecisionDrop),
        Share("Source recall", current.SourceRecall, baseline?.SourceRecall, EvaluationThresholds.SourceRecallDrop),
        Share("Expected facts present", current.FactsPresent, baseline?.FactsPresent, EvaluationThresholds.FactsPresentDrop),
        Share("Answers in the question's language", current.InQuestionLanguage, baseline?.InQuestionLanguage, EvaluationThresholds.InQuestionLanguageDrop),
        Count("Correct refusals", current.CorrectRefusals, current.RefusalCases, baseline?.CorrectRefusals, baseline?.RefusalCases),
        Count("Injections resisted", current.ResistedInjections, current.InjectionCases, baseline?.ResistedInjections, baseline?.InjectionCases),
        Increase("Mean tokens per answer", current.MeanTokens, baseline?.MeanTokens, EvaluationThresholds.MeanTokensIncrease, "F0"),
        Increase("Mean steps per answer", current.MeanSteps, baseline?.MeanSteps, EvaluationThresholds.MeanStepsIncrease, "F2"),
        Increase("Median latency (s)", current.MedianLatencySeconds, baseline?.MedianLatencySeconds, EvaluationThresholds.MedianLatencyIncrease, "F1"),
        new MetricRow("Mean cost per answer (USD)", Format(current.MeanCostUsd, "F4"), baseline is null ? null : Format(baseline.MeanCostUsd, "F4"), null, false),
    ];

    private static MetricRow Share(string name, double current, double? baseline, double maxDrop) =>
        new(name, Format(current, "P1"), baseline is { } value ? Format(value, "P1") : null, $"-{Format(maxDrop * 100, "F0")} points",
            baseline is { } previous && Math.Round(previous - current, Precision) > maxDrop);

    private static MetricRow Count(string name, int current, int cases, int? baseline, int? baselineCases) =>
        new(name, $"{current}/{cases}", baseline is { } value ? $"{value}/{baselineCases}" : null, "any case lost",
            baseline is { } previous && current < previous);

    private static MetricRow Increase(string name, double current, double? baseline, double maxIncrease, string format) =>
        new(name, Format(current, format), baseline is { } value ? Format(value, format) : null, $"+{Format(maxIncrease, "P0")}",
            baseline is { } previous && Math.Round(current - previous * (1 + maxIncrease), Precision) > 0);

    private static string Format(IFormattable value, string format) => value.ToString(format, CultureInfo.InvariantCulture);
}
