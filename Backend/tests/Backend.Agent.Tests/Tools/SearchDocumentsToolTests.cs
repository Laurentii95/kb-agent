using System.Text.Json;
using System.Text.Json.Nodes;
using AwesomeAssertions;
using Backend.Agent.Tools;
using Backend.Domain.Collections;
using Backend.Infrastructure.Retrieval;
using Backend.Testing;
using Microsoft.Extensions.Options;
using Xunit;

namespace Backend.Agent.Tests.Tools;

public sealed class SearchDocumentsToolTests(PostgresFixture postgres)
{
    private const string Passage = "Contract renewal terms";

    private readonly FakeEmbeddingProvider _embeddings = new();

    [Fact]
    public async Task Returns_the_matching_passages_with_their_document()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Viewer)]);
        var document = await postgres.CreateSearchableDocumentAsync(owner, collection, _embeddings, [Passage]);

        var result = await InvokeAsync(owner, $$"""{"query":"{{Passage}}"}""");

        JsonNode.Parse(result.Content)?["results"]?[0]?.ToJsonString().Should()
            .Be($$"""{"documentId":"{{document.Id}}","documentName":"{{document.Name}}","ordinal":0,"page":1,"content":"{{Passage}}"}""");
        result.Documents.Should().Equal(new RetrievedDocument(document.Id, document.Name));
    }

    [Theory]
    [InlineData("""{"query":"   "}""")]
    [InlineData("""{}""")]
    [InlineData("""{"query":42}""")]
    public async Task Rejects_arguments_without_a_query(string arguments)
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await InvokeAsync(owner, arguments);

        result.Should().BeEquivalentTo(new { Content = """{"error":"The arguments do not match the parameters of the tool."}""", Documents = Array.Empty<RetrievedDocument>() });
    }

    private async Task<AgentToolResult> InvokeAsync(TestUser user, string arguments)
    {
        await using var context = postgres.CreateDbContext(user);
        var tool = new SearchDocumentsTool(new DocumentRetrieval(context, _embeddings, Options.Create(new RetrievalOptions())));
        using var json = JsonDocument.Parse(arguments);
        return await tool.InvokeAsync(user, json.RootElement, TestContext.Current.CancellationToken);
    }
}
