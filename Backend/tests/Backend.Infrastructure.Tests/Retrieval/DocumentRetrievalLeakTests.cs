using System.Text.Json;
using Backend.Application.Documents.Retrieval;
using Backend.Infrastructure.Retrieval;
using Backend.Testing;
using Microsoft.Extensions.Options;
using Xunit;

namespace Backend.Infrastructure.Tests.Retrieval;

public sealed class DocumentRetrievalLeakTests(PostgresFixture postgres) : DocumentLeakTests(postgres, ReadAllAsync)
{
    private const int ChunksRead = 5;

    private static async Task<string> ReadAllAsync(Probe probe)
    {
        await using var context = probe.Postgres.CreateDbContext(probe.Caller, probe.LoggerFactory);
        var retrieval = new DocumentRetrieval(context, probe.Embeddings, Options.Create(new RetrievalOptions()));
        var cancellationToken = TestContext.Current.CancellationToken;

        var everywhere = await retrieval.SearchAsync(probe.Caller, new SearchQuery(probe.Canary), cancellationToken);
        var inTargetCollection = await retrieval.SearchAsync(
            probe.Caller, new SearchQuery(probe.Canary, [probe.CollectionId]), cancellationToken);
        var range = await retrieval.ReadAsync(probe.Caller, probe.DocumentId, new ChunkRange(0, ChunksRead), cancellationToken);
        return JsonSerializer.Serialize(everywhere.Concat(inTargetCollection)) + JsonSerializer.Serialize(range);
    }
}
