namespace Backend.Agent.Evaluation;

/// <summary>The cases a run completed, and why it stopped before the last one, if it did.</summary>
/// <param name="Results">The results of the completed cases, in order.</param>
/// <param name="StopReason">Why the run stopped early; none when every selected case completed.</param>
internal sealed record EvaluationOutcome(IReadOnlyList<CaseResult> Results, string? StopReason);
