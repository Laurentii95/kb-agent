using Backend.Application.Common.Abstractions;
using Backend.Application.Documents.Ingestion;
using Backend.Domain.Collections;
using Backend.Domain.Documents;
using Backend.Infrastructure.Ingestion;
using Npgsql;
using Xunit;

namespace Backend.Testing;

/// <summary>Creates documents whose chunks are stored, as their ingestion leaves them.</summary>
public static class SearchableDocuments
{
    /// <summary>Creates a document of a collection and stores its chunks, as a completed ingestion does.</summary>
    /// <param name="postgres">The shared test database.</param>
    /// <param name="owner">The owner of the tenant of the collection, acting in it.</param>
    /// <param name="collection">The collection of the document.</param>
    /// <param name="embeddings">The provider that embeds the chunks; its model is stored with them.</param>
    /// <param name="chunks">The text of every chunk, in reading order.</param>
    /// <param name="language">The detected language of the document.</param>
    /// <param name="status">The status the document is left in.</param>
    /// <param name="name">The name of the document; a unique PDF name when not given.</param>
    /// <returns>The new document.</returns>
    public static async Task<Document> CreateSearchableDocumentAsync(
        this PostgresFixture postgres,
        TestUser owner,
        Collection collection,
        IEmbeddingProvider embeddings,
        IReadOnlyList<string> chunks,
        DocumentLanguage language = DocumentLanguage.English,
        DocumentStatus status = DocumentStatus.Ready,
        string? name = null)
    {
        var document = await postgres.CreateDocumentAsync(owner, collection, name);
        var textChunks = chunks.Select((content, ordinal) => new TextChunk(ordinal, content, ordinal + 1)).ToList();
        var vectors = await embeddings.EmbedAsync(chunks, TestContext.Current.CancellationToken);
        await using (var context = postgres.CreateDbContext(owner))
        {
            await new DocumentChunkStore(context).ReplaceAsync(
                document, language, textChunks, vectors, embeddings.Model, TestContext.Current.CancellationToken);
        }

        await SetIngestionResultAsync(postgres, document, language, status);
        return document;
    }

    private static async Task SetIngestionResultAsync(
        PostgresFixture postgres, Document document, DocumentLanguage language, DocumentStatus status)
    {
        await using var connection = new NpgsqlConnection(postgres.MigrationsConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(
            "UPDATE documents SET status = @status, language = @language WHERE id = @id", connection);
        command.Parameters.AddWithValue("status", (short)status);
        command.Parameters.AddWithValue("language", (short)language);
        command.Parameters.AddWithValue("id", document.Id);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }
}
