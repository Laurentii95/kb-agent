using System.Text.Json;
using Backend.Application.Documents.Retrieval;
using Backend.Infrastructure.Retrieval;
using Backend.Testing;
using Microsoft.Extensions.Options;
using Xunit;

namespace Backend.Infrastructure.Tests.Retrieval;

public sealed class DocumentRetrievalLeakTests(PostgresFixture postgres) : DocumentLeakTests(postgres, SearchAsync)
{
    private static async Task<string> SearchAsync(Probe probe)
    {
        var everywhere = await SearchAsync(probe, new SearchQuery(probe.Canary));
        var inTargetCollection = await SearchAsync(probe, new SearchQuery(probe.Canary, [probe.CollectionId]));
        return JsonSerializer.Serialize(everywhere.Concat(inTargetCollection));
    }

    private static async Task<IReadOnlyList<ChunkHit>> SearchAsync(Probe probe, SearchQuery query)
    {
        await using var context = probe.Postgres.CreateDbContext(probe.Caller, probe.LoggerFactory);
        var retrieval = new DocumentRetrieval(context, probe.Embeddings, Options.Create(new RetrievalOptions()));
        return await retrieval.SearchAsync(probe.Caller, query, TestContext.Current.CancellationToken);
    }
}
