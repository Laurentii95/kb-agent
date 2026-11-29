using Backend.Application.Documents.Ingestion;
using Backend.Domain.Documents;

namespace Backend.Application.Common.Abstractions;

/// <summary>Stores the chunks of the ingested documents, with their embeddings, so they can be searched.</summary>
public interface IDocumentChunkStore
{
    /// <summary>Replaces all the chunks of a document at once with new ones.</summary>
    /// <param name="document">The document of the active tenant the chunks belong to.</param>
    /// <param name="language">The language of the document, which drives the search by words.</param>
    /// <param name="chunks">The new chunks, in reading order.</param>
    /// <param name="embeddings">The embedding of each chunk, in the order of the chunks.</param>
    /// <param name="embeddingModel">The model that computed the embeddings.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>A task completed once the new chunks replace the old ones.</returns>
    public Task ReplaceAsync(
        Document document,
        DocumentLanguage language,
        IReadOnlyList<TextChunk> chunks,
        IReadOnlyList<float[]> embeddings,
        string embeddingModel,
        CancellationToken cancellationToken);
}
