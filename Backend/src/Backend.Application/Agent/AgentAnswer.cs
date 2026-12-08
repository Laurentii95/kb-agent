namespace Backend.Application.Agent;

/// <summary>An answer of the agent, with the documents it cites.</summary>
public sealed record AgentAnswer
{
    /// <summary>The request that produced the answer, which records the documents it used.</summary>
    public required Guid AgentRequestId { get; init; }

    /// <summary>The catalog id of the model that answered.</summary>
    public required string ModelId { get; init; }

    /// <summary>The answer, in markdown, citing documents with <c>[[document id]]</c> markers.</summary>
    public required string Text { get; init; }

    /// <summary>The documents the answer cites, in the order they are first cited.</summary>
    public required IReadOnlyList<AgentCitation> Citations { get; init; }
}
