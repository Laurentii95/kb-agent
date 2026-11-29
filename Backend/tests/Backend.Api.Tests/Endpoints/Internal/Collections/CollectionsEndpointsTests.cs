using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Backend.Testing;
using Xunit;

namespace Backend.Api.Tests.Endpoints.Internal.Collections;

public sealed class CollectionsEndpointsTests(ApiFactory factory, PostgresFixture postgres) : IClassFixture<ApiFactory>
{
    private const string CollectionsPath = "/api/internal/collections";

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Answers_unauthorized_when_the_caller_is_anonymous()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);

        using var search = await PostAsync(client, $"{CollectionsPath}/search", new { });

        search.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Creates_a_collection_at_the_location_it_can_be_read_from()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);

        using var create = await PostAsync(client, CollectionsPath, new { name = "Contracts", description = (string?)null });
        var created = await ReadJsonAsync(create);
        var read = await client.GetFromJsonAsync<JsonElement>(create.Headers.Location, TestContext.Current.CancellationToken);

        create.StatusCode.Should().Be(HttpStatusCode.Created);
        (read.GetProperty("id").GetString(), read.GetProperty("access").GetString())
            .Should().Be((created.GetProperty("id").GetString(), "Manager"));
    }

    [Fact]
    public async Task Updates_searches_and_deletes_a_collection()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);
        var created = await ReadJsonAsync(await PostAsync(client, CollectionsPath, new { name = "Contracts", description = (string?)null }));
        var path = $"{CollectionsPath}/{created.GetProperty("id").GetString()}";

        using var update = await client.PutAsJsonAsync(
            path, new { name = "Invoices", description = "Paid", version = created.GetProperty("version").GetUInt32() },
            TestContext.Current.CancellationToken);
        var found = await ReadJsonAsync(await PostAsync(client, $"{CollectionsPath}/search?limit=10&sort=NameDesc", new { search = "voice" }));
        using var delete = await client.DeleteAsync(path, TestContext.Current.CancellationToken);
        using var read = await client.GetAsync(path, TestContext.Current.CancellationToken);

        update.StatusCode.Should().Be(HttpStatusCode.OK);
        found.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("name").GetString()).Should().Equal("Invoices");
        (found.GetProperty("totalCount").GetInt32(), found.GetProperty("limit").GetInt32()).Should().Be((1, 10));
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
        read.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Answers_not_found_with_the_error_code_for_a_collection_the_caller_cannot_see()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);

        using var read = await client.GetAsync($"{CollectionsPath}/{Guid.CreateVersion7()}", TestContext.Current.CancellationToken);

        read.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ReadJsonAsync(read)).GetProperty("code").GetString().Should().Be("collections.not_found");
    }

    [Fact]
    public async Task Answers_a_conflict_when_the_name_is_taken()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);
        using var first = await PostAsync(client, CollectionsPath, new { name = "Contracts", description = (string?)null });

        using var second = await PostAsync(client, CollectionsPath, new { name = "contracts", description = (string?)null });

        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ReadJsonAsync(second)).GetProperty("code").GetString().Should().Be("collections.name_already_exists");
    }

    [Fact]
    public async Task Reports_an_out_of_range_page_on_the_query_string_parameters()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);

        using var search = await PostAsync(client, $"{CollectionsPath}/search?offset=-1&limit=201", new { });
        var errors = (await ReadJsonAsync(search)).GetProperty("errors");

        search.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        errors.EnumerateObject().Select(field => field.Name).Should().Equal("offset", "limit");
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, string path, object body) =>
        client.PostAsJsonAsync(path, body, TestContext.Current.CancellationToken);

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
}
