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
}
