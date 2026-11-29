using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AwesomeAssertions;
using Backend.Api.Endpoints.Common;
using Backend.Testing;
using Xunit;

namespace Backend.Api.Tests.Endpoints.Internal.Documents;

public sealed class DocumentsEndpointsTests(ApiFactory factory, PostgresFixture postgres) : IClassFixture<ApiFactory>
{
    private const string DocumentsPath = "/api/internal/documents";

    private const string CollectionsPath = "/api/internal/collections";

    private static readonly byte[] PdfContent = Encoding.ASCII.GetBytes("%PDF-1.7\n%test\n");

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Answers_unauthorized_when_the_caller_is_anonymous()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);

        using var search = await client.PostAsJsonAsync(
            $"{DocumentsPath}/search", new { collectionId = Guid.CreateVersion7() }, TestContext.Current.CancellationToken);

        search.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Uploads_a_document_at_the_location_it_can_be_read_from()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);
        var collectionId = await CreateCollectionAsync(client);

        using var upload = await UploadAsync(client, collectionId, "Contract.pdf", PdfContent);
        var created = await ReadJsonAsync(upload);
        var read = await client.GetFromJsonAsync<JsonElement>(upload.Headers.Location, TestContext.Current.CancellationToken);

        upload.StatusCode.Should().Be(HttpStatusCode.Created);
        (read.GetProperty("id").GetString(), read.GetProperty("status").GetString(), read.GetProperty("format").GetString())
            .Should().Be((created.GetProperty("id").GetString(), "Pending", "Pdf"));
    }

    [Fact]
    public async Task Renames_searches_and_deletes_a_document()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);
        var collectionId = await CreateCollectionAsync(client);
        var created = await ReadJsonAsync(await UploadAsync(client, collectionId, "Contract.pdf", PdfContent));
        var path = $"{DocumentsPath}/{created.GetProperty("id").GetString()}";

        using var update = await client.PutAsJsonAsync(
            path, new { name = "Signed contract.pdf", version = created.GetProperty("version").GetUInt32() },
            TestContext.Current.CancellationToken);
        var found = await ReadJsonAsync(await client.PostAsJsonAsync(
            $"{DocumentsPath}/search?limit=10&sort=NameAsc",
            new { collectionId, status = new[] { "Pending" }, search = "signed" },
            TestContext.Current.CancellationToken));
        using var delete = await client.DeleteAsync(path, TestContext.Current.CancellationToken);
        using var read = await client.GetAsync(path, TestContext.Current.CancellationToken);

        update.StatusCode.Should().Be(HttpStatusCode.OK);
        found.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("name").GetString())
            .Should().Equal("Signed contract.pdf");
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
        read.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ReadJsonAsync(read)).GetProperty("code").GetString().Should().Be("documents.not_found");
    }

    [Fact]
    public async Task Reports_an_unsupported_file_on_the_file_field()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);
        var collectionId = await CreateCollectionAsync(client);

        using var upload = await UploadAsync(client, collectionId, "setup.exe", PdfContent);
        var errors = (await ReadJsonAsync(upload)).GetProperty("errors");

        upload.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        errors.EnumerateObject().Select(field => field.Name).Should().Equal("file");
    }

    [Fact]
    public async Task Refuses_an_upload_without_the_antiforgery_token()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);
        var collectionId = await CreateCollectionAsync(client);
        client.DefaultRequestHeaders.Remove(AntiforgeryFilter.HeaderName);

        using var upload = await UploadAsync(client, collectionId, "Contract.pdf", PdfContent);

        upload.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await ReadJsonAsync(upload)).GetProperty("code").GetString().Should().Be("common.antiforgery_invalid");
    }

    [Fact]
    public async Task Answers_a_conflict_when_a_collection_with_documents_is_deleted()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);
        var collectionId = await CreateCollectionAsync(client);
        using var upload = await UploadAsync(client, collectionId, "Contract.pdf", PdfContent);

        using var delete = await client.DeleteAsync($"{CollectionsPath}/{collectionId}", TestContext.Current.CancellationToken);

        delete.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ReadJsonAsync(delete)).GetProperty("code").GetString().Should().Be("collections.not_empty");
    }

    private static async Task<Guid> CreateCollectionAsync(HttpClient client)
    {
        using var create = await client.PostAsJsonAsync(
            CollectionsPath, new { name = $"Collection {Guid.CreateVersion7()}", description = (string?)null },
            TestContext.Current.CancellationToken);
        return (await ReadJsonAsync(create)).GetProperty("id").GetGuid();
    }

    private static Task<HttpResponseMessage> UploadAsync(HttpClient client, Guid collectionId, string fileName, byte[] content)
    {
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        var form = new MultipartFormDataContent
        {
            { new StringContent(collectionId.ToString()), "collectionId" },
            { file, "file", fileName },
        };
        return client.PostAsync(DocumentsPath, form, TestContext.Current.CancellationToken);
    }

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
}
