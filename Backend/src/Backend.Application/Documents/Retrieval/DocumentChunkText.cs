namespace Backend.Application.Documents.Retrieval;

/// <summary>The text of a chunk of a document, with its position.</summary>
public sealed record DocumentChunkText
{
    /// <summary>The position of the chunk in the document, from zero.</summary>
    public required int Ordinal { get; init; }

    /// <summary>The page the chunk starts on, for formats with pages; otherwise <see langword="null"/>.</summary>
    public required int? Page { get; init; }

    public required string Content { get; init; }
}
