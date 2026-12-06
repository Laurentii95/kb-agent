using System.ComponentModel.DataAnnotations;

namespace Backend.Agent.Evaluation;

/// <summary>Which model is evaluated, which model judges its answers, and whether the report becomes the new baseline.</summary>
internal sealed class EvaluationOptions
{
    public const string SectionName = "Evaluation";

    private const string MinMaxCostUsd = "0.01";

    private const string MaxMaxCostUsd = "100";

    /// <summary>The catalog id of the model the agent answers with.</summary>
    [Required]
    public string ModelId { get; init; } = default!;

    /// <summary>The catalog id of the model that checks the expected facts of the answers.</summary>
    [Required]
    public string JudgeModelId { get; init; } = default!;

    /// <summary>The Anthropic key of the project the evaluation is paid with.</summary>
    [Required]
    public string AnthropicApiKey { get; init; } = default!;

    /// <summary>Whether the report replaces the baseline of the model; only a run of every case can.</summary>
    public bool AcceptBaseline { get; init; }

    /// <summary>The ids of the cases to run, separated by commas; every case when empty.</summary>
    public string? CaseIds { get; init; }

    /// <summary>The estimated cost of the answers, in US dollars, after which the run stops before the next case.</summary>
    [Range(typeof(decimal), MinMaxCostUsd, MaxMaxCostUsd)]
    public decimal MaxCostUsd { get; init; }
}
