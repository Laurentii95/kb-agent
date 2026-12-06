namespace Backend.Agent.Evaluation;

/// <summary>A metric of the report, with its baseline and whether it regressed beyond its threshold.</summary>
/// <param name="Name">The name of the metric.</param>
/// <param name="Current">The value of the run.</param>
/// <param name="Baseline">The value of the baseline; none without a baseline.</param>
/// <param name="Threshold">The largest regression allowed; none when the metric has no threshold.</param>
/// <param name="Regressed">Whether the metric regressed beyond its threshold.</param>
internal sealed record MetricRow(string Name, string Current, string? Baseline, string? Threshold, bool Regressed);
