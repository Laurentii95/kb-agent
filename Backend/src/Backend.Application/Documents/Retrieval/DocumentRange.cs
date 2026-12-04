namespace Backend.Application.Documents.Retrieval;

/// <summary>A range of the chunks of a document, read in order.</summary>
public sealed record DocumentRange
{
    public required Guid DocumentId { get; init; }

    public required string DocumentName { get; init; }

    /// <summary>The number of chunks of the whole document.</summary>
    public required int ChunkCount { get; init; }

    /// <summary>The chunks of the range that exist, in reading order; empty when the range starts past the last chunk.</summary>
    public required IReadOnlyList<DocumentChunkText> Chunks { get; init; }
}
