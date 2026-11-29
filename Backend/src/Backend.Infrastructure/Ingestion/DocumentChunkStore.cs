using Backend.Application.Common.Abstractions;
using Backend.Application.Documents.Ingestion;
using Backend.Domain.Documents;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Pgvector;

namespace Backend.Infrastructure.Ingestion;

/// <summary>Stores the chunks of documents in the application database, with their vectors and their words for full-text search.</summary>
public sealed class DocumentChunkStore : IDocumentChunkStore
{
    /// <summary>The number of dimensions of the stored embeddings, fixed by the schema.</summary>
    public const int EmbeddingDimensions = 1024;

    private readonly AppDbContext _dbContext;

    public DocumentChunkStore(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task ReplaceAsync(
        Document document,
        DocumentLanguage language,
        IReadOnlyList<TextChunk> chunks,
        IReadOnlyList<float[]> embeddings,
        string embeddingModel,
        CancellationToken cancellationToken)
    {
        if (embeddings.Count != chunks.Count || embeddings.Any(embedding => embedding.Length != EmbeddingDimensions))
        {
            throw new ArgumentException(
                $"Every chunk needs one embedding of {EmbeddingDimensions} dimensions.", nameof(embeddings));
        }

        var searchConfiguration = SearchConfigurationOf(language);
        await _dbContext.Database.CreateExecutionStrategy().ExecuteAsync(
            async token =>
            {
                await using var transaction = await _dbContext.Database.BeginTransactionAsync(token);
                await _dbContext.Database.ExecuteSqlAsync(
                    $"DELETE FROM document_chunks WHERE document_id = {document.Id}", token);
                for (var index = 0; index < chunks.Count; index++)
                {
                    await InsertAsync(document, chunks[index], new Vector(embeddings[index]), embeddingModel, searchConfiguration, token);
                }

                await transaction.CommitAsync(token);
            },
            cancellationToken);
    }

    private Task InsertAsync(
        Document document, TextChunk chunk, Vector embedding, string embeddingModel, string searchConfiguration, CancellationToken cancellationToken) =>
        _dbContext.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO document_chunks (id, tenant_id, document_id, ordinal, page, content, search_vector, embedding, embedding_model)
            VALUES ({Guid.CreateVersion7()}, {document.TenantId}, {document.Id}, {chunk.Ordinal}, {chunk.Page}, {chunk.Content},
                    to_tsvector({searchConfiguration}::regconfig, {chunk.Content}), {new NpgsqlParameter<Vector> { TypedValue = embedding }}, {embeddingModel})
            """,
            cancellationToken);

    private static string SearchConfigurationOf(DocumentLanguage language) => language switch
    {
        DocumentLanguage.Italian => "italian",
        DocumentLanguage.German => "german",
        DocumentLanguage.Spanish => "spanish",
        DocumentLanguage.English => "english",
        DocumentLanguage.Other => "simple",
        _ => throw new ArgumentOutOfRangeException(nameof(language), language, "Unknown document language."),
    };
}
