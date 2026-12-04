using AwesomeAssertions;
using Backend.Application.Common.Abstractions;
using Backend.Application.Documents.Retrieval;
using Backend.Domain.Collections;
using Backend.Domain.Documents;
using Backend.Infrastructure.Ingestion;
using Backend.Infrastructure.Retrieval;
using Backend.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;

namespace Backend.Infrastructure.Tests.Retrieval;

public sealed class DocumentRetrievalTests(PostgresFixture postgres)
{
    private const string Query = "contract renewal";

    private const int RelatedAxis = 0;

    private readonly AxisEmbeddingProvider _embeddings = new(
        "test-model",
        new Dictionary<string, int>
        {
            [Query] = RelatedAxis,
            ["Verlängerung des Vertrags"] = RelatedAxis,
            ["Contract renewal terms"] = RelatedAxis,
        });

    [Fact]
    public async Task Returns_the_document_and_the_position_of_each_chunk()
    {
        var (owner, collection) = await CreateCollectionAsync();
        var document = await CreateDocumentAsync(owner, collection, "Contract renewal terms");

        var hits = await SearchAsync(owner, new SearchQuery(Query));

        hits.Should().BeEquivalentTo([new ChunkHit
        {
            DocumentId = document.Id,
            DocumentName = document.Name,
            Ordinal = 0,
            Page = 1,
            Content = "Contract renewal terms",
        }]);
    }

    [Fact]
    public async Task Finds_a_chunk_by_meaning_without_shared_words()
    {
        var (owner, collection) = await CreateCollectionAsync();
        await CreateDocumentAsync(owner, collection, "Holiday schedule");
        await CreateDocumentAsync(owner, collection, "Verlängerung des Vertrags", DocumentLanguage.German);

        var hits = await SearchAsync(owner, new SearchQuery(Query));

        hits.Select(hit => hit.Content).Should().Equal("Verlängerung des Vertrags", "Holiday schedule");
    }

    [Fact]
    public async Task Finds_a_chunk_by_words_with_the_language_of_its_document()
    {
        var (owner, collection) = await CreateCollectionAsync();
        await CreateDocumentAsync(owner, collection, "Holiday schedule");
        await CreateDocumentAsync(owner, collection, "I contratti dei fornitori", DocumentLanguage.Italian);

        var hits = await SearchAsync(owner, new SearchQuery("contratto"));

        hits.Select(hit => hit.Content).Should().Equal("I contratti dei fornitori", "Holiday schedule");
    }

    [Fact]
    public async Task Ranks_first_the_chunks_found_both_by_meaning_and_by_words()
    {
        var (owner, collection) = await CreateCollectionAsync();
        await CreateDocumentAsync(owner, collection, "Verlängerung des Vertrags", DocumentLanguage.German);
        await CreateDocumentAsync(owner, collection, "Renewal of the lease");
        await CreateDocumentAsync(owner, collection, "Contract renewal terms");

        var hits = await SearchAsync(owner, new SearchQuery(Query));

        hits.First().Content.Should().Be("Contract renewal terms");
    }

    [Fact]
    public async Task Searches_only_the_requested_collections()
    {
        var (owner, requested) = await CreateCollectionAsync();
        var other = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);
        var document = await CreateDocumentAsync(owner, requested, "Contract renewal terms");
        await CreateDocumentAsync(owner, other, "Contract renewal terms");

        var hits = await SearchAsync(owner, new SearchQuery(Query, [requested.Id]));

        hits.Select(hit => hit.DocumentId).Should().Equal(document.Id);
    }

    [Fact]
    public async Task Finds_nothing_when_no_requested_collection_is_readable()
    {
        var (owner, collection) = await CreateCollectionAsync();
        await CreateDocumentAsync(owner, collection, "Contract renewal terms");

        var hits = await SearchAsync(owner, new SearchQuery(Query, [Guid.CreateVersion7()]));

        hits.Should().BeEmpty();
    }

    [Fact]
    public async Task Ignores_the_chunks_embedded_by_another_model()
    {
        var (owner, collection) = await CreateCollectionAsync();
        var otherModel = new AxisEmbeddingProvider("other-model", new Dictionary<string, int>());
        await postgres.CreateSearchableDocumentAsync(owner, collection, otherModel, ["Contract renewal terms"]);

        var hits = await SearchAsync(owner, new SearchQuery(Query));

        hits.Should().BeEmpty();
    }

    [Theory]
    [InlineData(2, 2)]
    [InlineData(50, 3)]
    public async Task Returns_at_most_the_requested_number_of_chunks_within_the_maximum(int limit, int expected)
    {
        var (owner, collection) = await CreateCollectionAsync();
        await postgres.CreateSearchableDocumentAsync(
            owner, collection, _embeddings, ["Contract renewal terms", "One", "Two", "Three", "Four"]);

        var hits = await SearchAsync(owner, new SearchQuery(Query, Limit: limit), new RetrievalOptions { MaxLimit = 3 });

        hits.Should().HaveCount(expected);
    }

    [Fact]
    public async Task Lets_the_vector_index_continue_past_the_chunks_the_filters_exclude()
    {
        var owner = await postgres.CreateTenantAsync();
        await using var context = postgres.CreateDbContext(owner);

        var setting = await context.Database
            .SqlQuery<string>($"SELECT current_setting('hnsw.iterative_scan') AS \"Value\"")
            .SingleAsync(TestContext.Current.CancellationToken);

        setting.Should().Be("relaxed_order");
    }

    [Fact]
    public async Task Reads_the_chunks_of_the_range_in_order()
    {
        var (owner, collection) = await CreateCollectionAsync();
        var document = await postgres.CreateSearchableDocumentAsync(owner, collection, _embeddings, ["Zero", "One", "Two", "Three"]);

        var range = await ReadAsync(owner, document.Id, new ChunkRange(1, 2));

        range.Should().BeEquivalentTo(new DocumentRange
        {
            DocumentId = document.Id,
            DocumentName = document.Name,
            ChunkCount = 4,
            Chunks =
            [
                new DocumentChunkText { Ordinal = 1, Page = 2, Content = "One" },
                new DocumentChunkText { Ordinal = 2, Page = 3, Content = "Two" },
            ],
        });
    }

    [Fact]
    public async Task Shortens_a_range_longer_than_the_maximum()
    {
        var (owner, collection) = await CreateCollectionAsync();
        var document = await postgres.CreateSearchableDocumentAsync(owner, collection, _embeddings, ["Zero", "One", "Two"]);

        var range = await ReadAsync(owner, document.Id, new ChunkRange(0, int.MaxValue), new RetrievalOptions { MaxReadChunks = 2 });

        range.Should().BeEquivalentTo(new { Chunks = new[] { new { Content = "Zero" }, new { Content = "One" } } });
    }

    [Fact]
    public async Task Reads_no_chunks_when_the_range_starts_past_the_last_one()
    {
        var (owner, collection) = await CreateCollectionAsync();
        var document = await postgres.CreateSearchableDocumentAsync(owner, collection, _embeddings, ["Zero"]);

        var range = await ReadAsync(owner, document.Id, new ChunkRange(int.MaxValue, 5));

        range.Should().BeEquivalentTo(new { ChunkCount = 1, Chunks = Array.Empty<DocumentChunkText>() });
    }

    private async Task<(TestUser Owner, Collection Collection)> CreateCollectionAsync()
    {
        var owner = await postgres.CreateTenantAsync();
        return (owner, await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]));
    }

    private Task<Document> CreateDocumentAsync(
        TestUser owner, Collection collection, string content, DocumentLanguage language = DocumentLanguage.English) =>
        postgres.CreateSearchableDocumentAsync(owner, collection, _embeddings, [content], language);

    private async Task<IReadOnlyList<ChunkHit>> SearchAsync(TestUser user, SearchQuery query, RetrievalOptions? options = null)
    {
        await using var context = postgres.CreateDbContext(user);
        var retrieval = new DocumentRetrieval(context, _embeddings, Options.Create(options ?? new RetrievalOptions()));
        return await retrieval.SearchAsync(user, query, TestContext.Current.CancellationToken);
    }

    private async Task<DocumentRange?> ReadAsync(
        TestUser user, Guid documentId, ChunkRange range, RetrievalOptions? options = null)
    {
        await using var context = postgres.CreateDbContext(user);
        var retrieval = new DocumentRetrieval(context, _embeddings, Options.Create(options ?? new RetrievalOptions()));
        return await retrieval.ReadAsync(user, documentId, range, TestContext.Current.CancellationToken);
    }

    /// <summary>Embeds every text as a unit vector on its own axis, so texts sharing an axis have the same meaning.</summary>
    private sealed class AxisEmbeddingProvider(string model, IReadOnlyDictionary<string, int> axes) : IEmbeddingProvider
    {
        private readonly Dictionary<string, int> _unknownAxes = [];

        public string Model => model;

        public Task<IReadOnlyList<float[]>> EmbedAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<float[]>>(texts.Select(EmbeddingOf).ToList());

        private float[] EmbeddingOf(string text)
        {
            var embedding = new float[DocumentChunkStore.EmbeddingDimensions];
            embedding[AxisOf(text)] = 1;
            return embedding;
        }

        private int AxisOf(string text)
        {
            if (axes.TryGetValue(text, out var axis))
            {
                return axis;
            }

            if (!_unknownAxes.TryGetValue(text, out var unknownAxis))
            {
                unknownAxis = DocumentChunkStore.EmbeddingDimensions - 1 - _unknownAxes.Count;
                _unknownAxes[text] = unknownAxis;
            }

            return unknownAxis;
        }
    }
}
