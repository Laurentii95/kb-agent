namespace Backend.Application.Documents.Retrieval;

/// <summary>A chunk found by a search, with the document it comes from.</summary>
public sealed record ChunkHit
{
    public required Guid DocumentId { get; init; }

    public required string DocumentName { get; init; }

    /// <summary>The position of the chunk in the document, from zero.</summary>
    public required int Ordinal { get; init; }

    /// <summary>The page the chunk starts on, for formats with pages; otherwise <see langword="null"/>.</summary>
    public required int? Page { get; init; }

    public required string Content { get; init; }
}
