using AwesomeAssertions;
using Backend.Application.Documents.Ingestion;
using Backend.Domain.Documents;
using Backend.Infrastructure.Ingestion;
using Backend.Testing;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Infrastructure.Tests.Ingestion;

public sealed class DocumentChunkStoreTests(PostgresFixture postgres)
{
    private const string Model = "test-model";

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Stores_the_chunks_in_order_with_their_page_and_embedding_model()
    {
        var (owner, document) = await CreateDocumentAsync();

        await ReplaceAsync(owner, document, DocumentLanguage.English, [new TextChunk(0, "First", 1), new TextChunk(1, "Second", null)]);

        (await _records.ChunksOfAsync(document.Id)).Should().Equal(
            (0, 1, "First", Model, DocumentChunkStore.EmbeddingDimensions),
            (1, (int?)null, "Second", Model, DocumentChunkStore.EmbeddingDimensions));
    }

    [Fact]
    public async Task Replaces_the_previous_chunks_of_the_document()
    {
        var (owner, document) = await CreateDocumentAsync();
        await ReplaceAsync(owner, document, DocumentLanguage.English, [new TextChunk(0, "Old one", null), new TextChunk(1, "Old two", null)]);

        await ReplaceAsync(owner, document, DocumentLanguage.English, [new TextChunk(0, "New", null)]);

        (await _records.ChunksOfAsync(document.Id)).Select(chunk => chunk.Content).Should().Equal("New");
    }

    [Theory]
    [InlineData(DocumentLanguage.Italian, "italian", 1)]
    [InlineData(DocumentLanguage.Other, "simple", 0)]
    public async Task Indexes_the_words_with_the_search_configuration_of_the_language(
        DocumentLanguage language, string configuration, int matches)
    {
        var (owner, document) = await CreateDocumentAsync();

        await ReplaceAsync(owner, document, language, [new TextChunk(0, "I contratti dei fornitori", null)]);

        (await _records.CountMatchingChunksAsync(document.Id, configuration, "contratto")).Should().Be(matches);
    }

    [Fact]
    public async Task Rejects_embeddings_with_another_number_of_dimensions()
    {
        var (owner, document) = await CreateDocumentAsync();
        await using var context = postgres.CreateDbContext(owner);

        var replace = () => new DocumentChunkStore(context).ReplaceAsync(
            document, DocumentLanguage.English, [new TextChunk(0, "Text", null)], [new float[3]], Model,
            TestContext.Current.CancellationToken);

        await replace.Should().ThrowAsync<ArgumentException>();
        (await _records.ChunksOfAsync(document.Id)).Should().BeEmpty();
    }

    [Fact]
    public async Task Shows_the_chunks_only_to_the_tenant_of_the_document()
    {
        var (owner, document) = await CreateDocumentAsync();
        var other = await postgres.CreateTenantAsync();
        await ReplaceAsync(owner, document, DocumentLanguage.English, [new TextChunk(0, "Text", null)]);

        (await CountVisibleChunksAsync(owner, document)).Should().Be(1);
        (await CountVisibleChunksAsync(other, document)).Should().Be(0);
    }

    [Fact]
    public async Task Deletes_the_chunks_with_their_document()
    {
        var (owner, document) = await CreateDocumentAsync();
        await ReplaceAsync(owner, document, DocumentLanguage.English, [new TextChunk(0, "Text", null)]);
        await using var context = postgres.CreateDbContext(owner);

        await context.Documents.Where(candidate => candidate.Id == document.Id)
            .ExecuteDeleteAsync(TestContext.Current.CancellationToken);

        (await _records.ChunksOfAsync(document.Id)).Should().BeEmpty();
    }

    private async Task<(TestUser Owner, Document Document)> CreateDocumentAsync()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner);
        return (owner, await postgres.CreateDocumentAsync(owner, collection));
    }

    private async Task ReplaceAsync(TestUser owner, Document document, DocumentLanguage language, IReadOnlyList<TextChunk> chunks)
    {
        await using var context = postgres.CreateDbContext(owner);
        var embeddings = await new FakeEmbeddingProvider().EmbedAsync(
            chunks.Select(chunk => chunk.Content).ToList(), TestContext.Current.CancellationToken);
        await new DocumentChunkStore(context).ReplaceAsync(
            document, language, chunks, embeddings, Model, TestContext.Current.CancellationToken);
    }

    private async Task<int> CountVisibleChunksAsync(TestUser user, Document document)
    {
        await using var context = postgres.CreateDbContext(user);
        return await context.Database
            .SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM document_chunks WHERE document_id = {document.Id}")
            .SingleAsync(TestContext.Current.CancellationToken);
    }
}
