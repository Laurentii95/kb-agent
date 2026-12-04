using System.Text.Json;
using AwesomeAssertions;
using Backend.Agent.Tools;
using Backend.Domain.Collections;
using Backend.Domain.Documents;
using Backend.Testing;
using Xunit;

namespace Backend.Agent.Tests.Tools;

public sealed class ListDocumentsToolTests(PostgresFixture postgres)
{
    private static readonly DateTimeOffset January = new(2026, 1, 15, 0, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset March = new(2026, 3, 15, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Lists_the_ready_documents_newest_first()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Viewer)]);
        var older = await CreateDocumentAsync(owner, collection, "Older.pdf", January);
        var newer = await CreateDocumentAsync(owner, collection, "Newer.pdf", March);
        await CreateDocumentAsync(owner, collection, "Pending.pdf", March, DocumentStatus.Pending);

        var result = await InvokeAsync(owner, "{}");

        result.Content.Should().Be(
            $$"""{"documents":[{{Listed(newer)}},{{Listed(older)}}],"totalCount":2,"offset":0,"limit":20}""");
        result.Documents.Should().Equal(new RetrievedDocument(newer.Id, newer.Name), new RetrievedDocument(older.Id, older.Name));
    }

    [Fact]
    public async Task Filters_by_collection_upload_time_and_name()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Viewer)]);
        var other = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Viewer)]);
        var expected = await CreateDocumentAsync(owner, collection, "Supplier contract.pdf", March);
        await CreateDocumentAsync(owner, collection, "Supplier invoice.pdf", March);
        await CreateDocumentAsync(owner, collection, "Supplier contract 2025.pdf", January);
        await CreateDocumentAsync(owner, other, "Supplier contract.pdf", March);

        var result = await InvokeAsync(
            owner, $$"""{"collectionId":"{{collection.Id}}","createdFrom":"2026-02-01T00:00:00Z","createdTo":"2026-04-01T00:00:00+02:00","search":" CONTRACT "}""");

        result.Documents.Should().Equal(new RetrievedDocument(expected.Id, expected.Name));
    }

    [Fact]
    public async Task Returns_the_requested_page()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Viewer)]);
        var older = await CreateDocumentAsync(owner, collection, "Older.pdf", January);
        await CreateDocumentAsync(owner, collection, "Newer.pdf", March);

        var result = await InvokeAsync(owner, """{"offset":1,"limit":1}""");

        result.Content.Should().Be(
            $$"""{"documents":[{{Listed(older)}}],"totalCount":2,"offset":1,"limit":1}""");
    }

    [Theory]
    [InlineData("""{"limit":51}""")]
    [InlineData("""{"limit":0}""")]
    [InlineData("""{"offset":-1}""")]
    [InlineData("""{"createdFrom":"yesterday"}""")]
    public async Task Rejects_invalid_arguments(string arguments)
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await InvokeAsync(owner, arguments);

        result.Content.Should().Be("""{"error":"The arguments do not match the parameters of the tool."}""");
    }

    private static string Listed(Document document) =>
        $$"""{"documentId":"{{document.Id}}","name":"{{document.Name}}","collectionId":"{{document.CollectionId}}","createdAt":"{{document.CreatedAt:yyyy-MM-ddTHH:mm:ss+00:00}}"}""";

    private async Task<Document> CreateDocumentAsync(
        TestUser owner, Collection collection, string name, DateTimeOffset createdAt, DocumentStatus status = DocumentStatus.Ready)
    {
        var document = await postgres.CreateDocumentAsync(owner, collection, name, createdAt);
        await postgres.SetDocumentStatusAsync(document, status);
        return document;
    }

    private async Task<AgentToolResult> InvokeAsync(TestUser user, string arguments)
    {
        await using var context = postgres.CreateDbContext(user);
        var tool = new ListDocumentsTool(context);
        using var json = JsonDocument.Parse(arguments);
        return await tool.InvokeAsync(user, json.RootElement, TestContext.Current.CancellationToken);
    }
}
