using AwesomeAssertions;
using Backend.Domain.Agent;
using Backend.Domain.Audit;
using Backend.Testing;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Infrastructure.Tests.Persistence;

public sealed class AgentRequestPersistenceTests(PostgresFixture postgres)
{
    private static readonly DateTimeOffset StartedAt = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Stores_the_steps_and_the_documents_saved_while_the_request_runs()
    {
        var owner = await postgres.CreateTenantAsync();
        var (retrieved, cited) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        var request = AgentRequest.Start(owner.ActiveTenantId, (AuditActorType.User, owner.Id), TestLlmModels.Fast, StartedAt);
        await using (var context = postgres.CreateDbContext(owner))
        {
            context.AgentRequests.Add(request);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
            request.RecordStep(new AgentTokenUsage(100, 20, 80, 0));
            request.RecordDocuments([retrieved, cited], AgentDocumentAccess.Retrieved);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
            request.RecordStep(new AgentTokenUsage(150, 40, 0, 80));
            request.RecordDocuments([cited], AgentDocumentAccess.Cited);
            request.Complete(StartedAt.AddSeconds(5));
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var stored = await ReadAsync(owner, request.Id);

        stored.Should().BeEquivalentTo(new
        {
            ActorType = AuditActorType.User,
            ActorId = owner.Id,
            ModelId = TestLlmModels.Fast,
            Status = AgentRequestStatus.Completed,
            CompletedAt = StartedAt.AddSeconds(5),
            Steps = new[]
            {
                new { Ordinal = 0, InputTokens = 100L, OutputTokens = 20L, CacheWriteTokens = 80L, CacheReadTokens = 0L },
                new { Ordinal = 1, InputTokens = 150L, OutputTokens = 40L, CacheWriteTokens = 0L, CacheReadTokens = 80L },
            },
            Documents = new[]
            {
                new { DocumentId = retrieved, Access = AgentDocumentAccess.Retrieved },
                new { DocumentId = cited, Access = AgentDocumentAccess.Retrieved },
                new { DocumentId = cited, Access = AgentDocumentAccess.Cited },
            },
        });
    }

    [Fact]
    public async Task Records_a_document_once_per_kind_of_access()
    {
        var owner = await postgres.CreateTenantAsync();
        var documentId = Guid.CreateVersion7();
        var request = AgentRequest.Start(owner.ActiveTenantId, (AuditActorType.User, owner.Id), TestLlmModels.Fast, StartedAt);
        request.RecordDocuments([documentId, documentId], AgentDocumentAccess.Retrieved);
        request.RecordDocuments([documentId], AgentDocumentAccess.Retrieved);
        await using (var context = postgres.CreateDbContext(owner))
        {
            context.AgentRequests.Add(request);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var stored = await ReadAsync(owner, request.Id);

        stored.Should().BeEquivalentTo(new { Documents = new[] { new { DocumentId = documentId } } });
    }

    private async Task<AgentRequest?> ReadAsync(TestUser user, Guid requestId)
    {
        await using var context = postgres.CreateDbContext(user);
        return await context.AgentRequests.AsNoTracking()
            .Include(request => request.Steps.OrderBy(step => step.Ordinal))
            .Include(request => request.Documents.OrderBy(document => document.Access).ThenBy(document => document.Id))
            .SingleOrDefaultAsync(request => request.Id == requestId, TestContext.Current.CancellationToken);
    }
}
