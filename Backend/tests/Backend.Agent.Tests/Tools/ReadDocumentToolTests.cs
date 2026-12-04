using System.Text.Json;
using AwesomeAssertions;
using Backend.Agent.Tools;
using Backend.Domain.Collections;
using Backend.Domain.Documents;
using Backend.Infrastructure.Retrieval;
using Backend.Testing;
using Microsoft.Extensions.Options;
using Xunit;

namespace Backend.Agent.Tests.Tools;

public sealed class ReadDocumentToolTests(PostgresFixture postgres)
{
    private readonly FakeEmbeddingProvider _embeddings = new();

    [Fact]
    public async Task Returns_the_chunks_of_the_range_with_the_size_of_the_document()
    {
        var (owner, document) = await CreateDocumentAsync();

        var result = await InvokeAsync(owner, Arguments(document.Id, firstChunk: 1, chunkCount: 2));

        result.Content.Should().Be(
            $$"""{"documentId":"{{document.Id}}","documentName":"{{document.Name}}","chunkCount":3,"chunks":[{"ordinal":1,"page":2,"content":"One"},{"ordinal":2,"page":3,"content":"Two"}]}""");
        result.Documents.Should().Equal(new RetrievedDocument(document.Id, document.Name));
    }

    [Fact]
    public async Task Asks_to_narrow_a_range_longer_than_the_maximum()
    {
        var (owner, document) = await CreateDocumentAsync();

        var result = await InvokeAsync(owner, Arguments(document.Id, firstChunk: 0, chunkCount: 3), new AgentOptions { MaxReadChunks = 2 });

        result.Should().BeEquivalentTo(new
        {
            Content = """{"error":"Read at most 2 chunks per call: narrow the range to the chunks you need."}""",
            Documents = Array.Empty<RetrievedDocument>(),
        });
    }

    [Fact]
    public async Task Reports_a_missing_document_as_not_found()
    {
        var (owner, _) = await CreateDocumentAsync();

        var result = await InvokeAsync(owner, Arguments(Guid.CreateVersion7(), firstChunk: 0, chunkCount: 1));

        result.Should().BeEquivalentTo(new { Content = """{"error":"Document not found."}""", Documents = Array.Empty<RetrievedDocument>() });
    }

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(0, 0)]
    public async Task Rejects_a_range_without_chunks(int firstChunk, int chunkCount)
    {
        var (owner, document) = await CreateDocumentAsync();

        var result = await InvokeAsync(owner, Arguments(document.Id, firstChunk, chunkCount));

        result.Content.Should().Be("""{"error":"The arguments do not match the parameters of the tool."}""");
    }

    private static string Arguments(Guid documentId, int firstChunk, int chunkCount) =>
        $$"""{"documentId":"{{documentId}}","firstChunk":{{firstChunk}},"chunkCount":{{chunkCount}}}""";

    private async Task<(TestUser Owner, Document Document)> CreateDocumentAsync()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Viewer)]);
        return (owner, await postgres.CreateSearchableDocumentAsync(owner, collection, _embeddings, ["Zero", "One", "Two"]));
    }

    private async Task<AgentToolResult> InvokeAsync(TestUser user, string arguments, AgentOptions? options = null)
    {
        await using var context = postgres.CreateDbContext(user);
        var tool = new ReadDocumentTool(
            new DocumentRetrieval(context, _embeddings, Options.Create(new RetrievalOptions())),
            Options.Create(options ?? new AgentOptions()));
        using var json = JsonDocument.Parse(arguments);
        return await tool.InvokeAsync(user, json.RootElement, TestContext.Current.CancellationToken);
    }
}
