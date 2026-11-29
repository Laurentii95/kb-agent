namespace Backend.Application.Documents.Ingestion;

/// <summary>A block of text extracted from a document, such as a paragraph or a heading, in reading order.</summary>
/// <param name="Text">The text of the block, without leading and trailing white space.</param>
/// <param name="Page">The page the block is on, for formats with pages; otherwise <see langword="null"/>.</param>
public sealed record TextBlock(string Text, int? Page);
