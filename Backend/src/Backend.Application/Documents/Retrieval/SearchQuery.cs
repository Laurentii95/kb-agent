namespace Backend.Application.Documents.Retrieval;

/// <summary>A search of the content of the documents.</summary>
/// <param name="Text">The words or the question to search for.</param>
/// <param name="CollectionIds">The collections to search in, among the readable ones; all the readable ones when <see langword="null"/>.</param>
/// <param name="Limit">The largest number of chunks to return, capped by the configured maximum; the configured default when <see langword="null"/>.</param>
public sealed record SearchQuery(string Text, IReadOnlyList<Guid>? CollectionIds = null, int? Limit = null);
