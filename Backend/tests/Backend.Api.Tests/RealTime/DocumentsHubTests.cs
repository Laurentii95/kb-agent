using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Backend.Domain.Collections;
using Backend.Testing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Xunit;

namespace Backend.Api.Tests.RealTime;

public sealed class DocumentsHubTests(ApiFactory factory, PostgresFixture postgres) : IClassFixture<ApiFactory>
{
    private const string CollectionsPath = "/api/internal/collections";

    private const string WatchCollection = "WatchCollection";

    private const string UnwatchCollection = "UnwatchCollection";

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Refuses_the_connection_when_the_caller_is_anonymous()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);
        await using var connection = DocumentsHubClient.Create(factory, client);

        var start = () => connection.StartAsync(TestContext.Current.CancellationToken);

        (await start.Should().ThrowAsync<HttpRequestException>()).Which.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Watches_and_unwatches_a_collection_the_caller_has_a_grant_on()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);
        var collectionId = await CreateCollectionAsync(client);
        await using var connection = await DocumentsHubClient.ConnectAsync(factory, client);

        var watch = async () =>
        {
            await connection.InvokeAsync(WatchCollection, collectionId, TestContext.Current.CancellationToken);
            await connection.InvokeAsync(UnwatchCollection, collectionId, TestContext.Current.CancellationToken);
        };

        await watch.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Refuses_to_watch_a_collection_of_another_tenant_as_not_found()
    {
        using var owner = await SignedInClient.CreateAsync(factory, _records);
        using var stranger = await SignedInClient.CreateAsync(factory, _records);
        var collectionId = await CreateCollectionAsync(owner);
        await using var connection = await DocumentsHubClient.ConnectAsync(factory, stranger);

        var watch = () => connection.InvokeAsync(WatchCollection, collectionId, TestContext.Current.CancellationToken);

        (await watch.Should().ThrowAsync<HubException>()).Which.Message.Should().EndWith(CollectionErrors.NotFound.Code);
    }

    private static async Task<Guid> CreateCollectionAsync(HttpClient client)
    {
        using var create = await client.PostAsJsonAsync(
            CollectionsPath, new { name = $"Collection {Guid.CreateVersion7()}", description = (string?)null },
            TestContext.Current.CancellationToken);
        return (await create.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken))
            .GetProperty("id").GetGuid();
    }
}
