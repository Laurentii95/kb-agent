namespace Backend.Agent.Evaluation;

/// <summary>The outcome of a run: the models, the metrics and the result of every case.</summary>
/// <param name="ModelId">The catalog id of the model the agent answered with.</param>
/// <param name="JudgeModelId">The catalog id of the model that judged the answers.</param>
/// <param name="StartedAt">When the run started.</param>
/// <param name="Complete">Whether every case of the set ran; only a complete run is compared with the baseline or becomes one.</param>
/// <param name="StopReason">Why the run stopped before its last case; none when it did not.</param>
/// <param name="Summary">The metrics over the completed cases.</param>
/// <param name="Cases">The result of every completed case, in the order of the cases.</param>
internal sealed record EvaluationReport(
    string ModelId,
    string JudgeModelId,
    DateTimeOffset StartedAt,
    bool Complete,
    string? StopReason,
    EvaluationSummary Summary,
    IReadOnlyList<CaseResult> Cases);
