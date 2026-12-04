namespace Backend.Application.Documents.Retrieval;

/// <summary>A range of consecutive chunks of a document, by their position.</summary>
/// <param name="First">The position of the first chunk, from zero.</param>
/// <param name="Count">How many chunks to read from the first one.</param>
public sealed record ChunkRange(int First, int Count);
