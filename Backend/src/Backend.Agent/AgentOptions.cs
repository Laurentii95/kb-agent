using System.ComponentModel.DataAnnotations;

namespace Backend.Agent;

/// <summary>The limits of the agent loop and of its tools.</summary>
public sealed class AgentOptions
{
    public const string SectionName = "Agent";

    private const int MaxStepsLimit = 50;

    private const int MaxOutputTokensLimit = 64_000;

    private const int MaxReadChunksLimit = 20;

    private const int MaxHistoryTurnsLimit = 50;

    private const int MaxTokenBudgetLimit = 10_000_000;

    private const string MinConfirmationLifetime = "00:01:00";

    private const string MaxConfirmationLifetime = "1.00:00:00";

    /// <summary>The largest number of calls to the model in one request; the last one cannot use tools, so it answers.</summary>
    [Range(1, MaxStepsLimit)]
    public int MaxSteps { get; init; } = 8;

    /// <summary>The largest number of tokens the model writes in one call.</summary>
    [Range(1, MaxOutputTokensLimit)]
    public int MaxOutputTokens { get; init; } = 4096;

    /// <summary>The largest number of chunks the model reads from a document in one call of the read tool.</summary>
    [Range(1, MaxReadChunksLimit)]
    public int MaxReadChunks { get; init; } = 5;

    /// <summary>The largest number of earlier turns of a conversation sent to the model with a question, the most recent ones.</summary>
    [Range(0, MaxHistoryTurnsLimit)]
    public int MaxHistoryTurns { get; init; } = 10;

    /// <summary>The tokens a request may use without the confirmation of the user, input and output of every step together.</summary>
    [Range(1, MaxTokenBudgetLimit)]
    public int SoftTokenBudget { get; init; } = 150_000;

    /// <summary>The tokens a confirmed request may use; once the next step would exceed them, the model must answer.</summary>
    [Range(1, MaxTokenBudgetLimit)]
    public int MaxTokenBudget { get; init; } = 600_000;

    /// <summary>How long a paused request waits for the confirmation of the user before it can no longer be resumed.</summary>
    [Range(typeof(TimeSpan), MinConfirmationLifetime, MaxConfirmationLifetime)]
    public TimeSpan ConfirmationLifetime { get; init; } = TimeSpan.FromHours(2);
}
