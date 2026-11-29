namespace Backend.Application.Documents.Ingestion;

/// <summary>A part of the text of a document, embedded and searched on its own.</summary>
/// <param name="Ordinal">The position of the chunk in the document, from zero.</param>
/// <param name="Content">The text of the chunk.</param>
/// <param name="Page">The page the chunk starts on, for formats with pages; otherwise <see langword="null"/>.</param>
public sealed record TextChunk(int Ordinal, string Content, int? Page);
