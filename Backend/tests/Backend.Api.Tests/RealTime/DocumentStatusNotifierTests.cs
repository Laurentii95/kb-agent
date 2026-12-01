using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Documents;
using Backend.Infrastructure.RealTime;
using Backend.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Api.Tests.RealTime;

public sealed class DocumentStatusNotifierTests(ApiFactory factory, PostgresFixture postgres) : IClassFixture<ApiFactory>
{
    private const string CollectionsPath = "/api/internal/collections";

    private const string WatchCollection = "WatchCollection";

    private static readonly TimeSpan DeliveryTimeout = TimeSpan.FromSeconds(10);

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Delivers_only_the_status_changes_of_the_watched_collection_through_the_backplane()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);
        var watchedId = await CreateCollectionAsync(client);
        var otherId = await CreateCollectionAsync(client);
        await using var connection = await DocumentsHubClient.ConnectAsync(factory, client);
        var received = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.On<JsonElement>(SignalRDocumentStatusNotifier.MessageName, message => received.TrySetResult(message));
        await connection.InvokeAsync(WatchCollection, watchedId, TestContext.Current.CancellationToken);
        var notifier = factory.Services.GetRequiredService<IDocumentStatusNotifier>();
        var other = DocumentIn(otherId);
        var watched = DocumentIn(watchedId);

        await notifier.NotifyAsync(other, TestContext.Current.CancellationToken);
        await notifier.NotifyAsync(watched, TestContext.Current.CancellationToken);
        var message = await received.Task.WaitAsync(DeliveryTimeout, TestContext.Current.CancellationToken);

        (message.GetProperty("documentId").GetGuid(), message.GetProperty("status").GetString(),
                message.GetProperty("failureReason").ValueKind)
            .Should().Be((watched.Id, "Pending", JsonValueKind.Null));
    }

    private static async Task<Guid> CreateCollectionAsync(HttpClient client)
    {
        using var create = await client.PostAsJsonAsync(
            CollectionsPath, new { name = $"Collection {Guid.CreateVersion7()}", description = (string?)null },
            TestContext.Current.CancellationToken);
        return (await create.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken))
            .GetProperty("id").GetGuid();
    }

    private static Document DocumentIn(Guid collectionId) =>
        Document.Create(
            Guid.CreateVersion7(), collectionId, "Contract.pdf", DocumentFormat.Pdf, 1, Guid.CreateVersion7(), DateTimeOffset.UnixEpoch);
}
