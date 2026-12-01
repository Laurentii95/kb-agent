using Backend.Application.Documents.Retrieval;

namespace Backend.Application.Common.Abstractions;

/// <summary>Searches the content of the documents, only among those the caller is allowed to read.</summary>
public interface IDocumentRetrieval
{
    /// <summary>Searches the chunks the user is allowed to read, by meaning and by words.</summary>
    /// <param name="user">The caller; only the ready documents of the collections they can read in their active tenant are searched.</param>
    /// <param name="query">The search text and the optional filters.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The best matching chunks, best first, with the document they come from.</returns>
    public Task<IReadOnlyList<ChunkHit>> SearchAsync(ICurrentUser user, SearchQuery query, CancellationToken cancellationToken);
}
