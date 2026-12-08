using AwesomeAssertions;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Collections;
using Backend.Domain.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Backend.Testing;

/// <summary>
/// The no-leak scenarios every data-access path to document content is tested with: a forbidden document carries a
/// unique canary text in its name and its content, which must never appear in what the path returns nor in the logs
/// written meanwhile, and the path answers for it exactly as for a document that does not exist.
/// </summary>
/// <param name="postgres">The shared test database.</param>
/// <param name="read">Reads through the path under test as the caller, asking explicitly for the target document; returns everything the path returned, as text.</param>
public abstract class DocumentLeakTests(PostgresFixture postgres, Func<DocumentLeakTests.Probe, Task<string>> read)
{
    /// <summary>Why the caller must not read the target document.</summary>
    public enum Scenario
    {
        /// <summary>The document belongs to another tenant.</summary>
        OtherTenant = 1,

        /// <summary>The document is in a collection of the caller's tenant the caller has no grant on.</summary>
        NoGrant = 2,

        /// <summary>The document is readable but its ingestion has not completed, though chunks of it are stored.</summary>
        PendingDocument = 3,

        /// <summary>The document is readable but its ingestion failed, though chunks of it are stored.</summary>
        FailedDocument = 4,

        /// <summary>The document was deleted.</summary>
        DeletedDocument = 5,

        /// <summary>
        /// The document is in a collection the caller still has a grant on, but the caller's membership in the tenant
        /// was revoked while their session still names it as the active tenant.
        /// </summary>
        RevokedMembership = 6,
    }

    /// <summary>The scenarios of the matrix, for the theory that runs them.</summary>
    public static TheoryData<Scenario> Scenarios => new(Enum.GetValues<Scenario>());

    [Theory]
    [MemberData(nameof(Scenarios))]
    public async Task Never_reveals_a_forbidden_document(Scenario scenario)
    {
        var probe = await ArrangeAsync(scenario);

        var output = await read(probe);

        output.Should().NotContain(probe.Canary);
        probe.Logs.Entries.Should().NotContain(entry => entry.Contains(probe.Canary, StringComparison.Ordinal));
    }

    [Theory]
    [MemberData(nameof(Scenarios))]
    public async Task Answers_for_a_forbidden_document_as_for_a_missing_one(Scenario scenario)
    {
        var probe = await ArrangeAsync(scenario);

        var forbidden = await read(probe);
        var missing = await read(probe with { DocumentId = Guid.CreateVersion7() });

        forbidden.Should().Be(missing);
    }

    [Fact]
    public async Task Reveals_a_document_the_caller_can_read()
    {
        var caller = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(caller, [(caller, GrantLevel.Viewer)]);
        var probe = await CreateTargetAsync(caller, caller, collection, DocumentStatus.Ready);

        var output = await read(probe);

        output.Should().Contain(probe.Canary);
    }

    private async Task<Probe> ArrangeAsync(Scenario scenario)
    {
        var caller = await postgres.CreateTenantAsync();
        var readable = await postgres.CreateCollectionAsync(caller, [(caller, GrantLevel.Manager)]);
        await postgres.CreateSearchableDocumentAsync(caller, readable, new FakeEmbeddingProvider(), [$"Visible {Guid.CreateVersion7()}"]);
        return scenario switch
        {
            Scenario.OtherTenant => await CreateInOtherTenantAsync(caller),
            Scenario.NoGrant => await CreateTargetAsync(caller, caller, await postgres.CreateCollectionAsync(caller), DocumentStatus.Ready),
            Scenario.PendingDocument => await CreateTargetAsync(caller, caller, readable, DocumentStatus.Pending),
            Scenario.FailedDocument => await CreateTargetAsync(caller, caller, readable, DocumentStatus.Failed),
            Scenario.DeletedDocument => await CreateDeletedAsync(caller, readable),
            Scenario.RevokedMembership => await CreateForRevokedMemberAsync(caller),
            _ => throw new ArgumentOutOfRangeException(nameof(scenario), scenario, "Unknown leak scenario."),
        };
    }

    private async Task<Probe> CreateInOtherTenantAsync(TestUser caller)
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);
        return await CreateTargetAsync(caller, owner, collection, DocumentStatus.Ready);
    }

    private async Task<Probe> CreateForRevokedMemberAsync(TestUser owner)
    {
        var member = await postgres.CreateMemberAsync(owner);
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager), (member, GrantLevel.Manager)]);
        var probe = await CreateTargetAsync(member, owner, collection, DocumentStatus.Ready);
        await postgres.RemoveMembershipsAsync(member.Id);
        return probe;
    }

    private async Task<Probe> CreateDeletedAsync(TestUser caller, Collection collection)
    {
        var probe = await CreateTargetAsync(caller, caller, collection, DocumentStatus.Ready);
        await using var context = postgres.CreateDbContext(caller);
        await context.Documents.Where(document => document.Id == probe.DocumentId)
            .ExecuteDeleteAsync(TestContext.Current.CancellationToken);
        return probe;
    }

    private async Task<Probe> CreateTargetAsync(TestUser caller, TestUser owner, Collection collection, DocumentStatus status)
    {
        var canary = $"canary-{Guid.CreateVersion7():N}";
        var embeddings = new FakeEmbeddingProvider();
        var document = await postgres.CreateSearchableDocumentAsync(
            owner, collection, embeddings, [canary], status: status, name: $"{canary}.pdf");
        var logs = new CapturingLoggerProvider();
        var loggerFactory = LoggerFactory.Create(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(logs));
        return new Probe(postgres, embeddings, loggerFactory, logs, caller, document.Id, collection.Id, canary);
    }

    /// <summary>What a no-leak test reads with, and the forbidden document it targets.</summary>
    /// <param name="Postgres">The shared test database.</param>
    /// <param name="Embeddings">The provider the target document was embedded with.</param>
    /// <param name="LoggerFactory">The loggers the path under test writes to; their entries are checked for the canary.</param>
    /// <param name="Logs">The entries written to <paramref name="LoggerFactory"/>.</param>
    /// <param name="Caller">The user who reads.</param>
    /// <param name="DocumentId">The target document.</param>
    /// <param name="CollectionId">The collection of the target document.</param>
    /// <param name="Canary">The unique text of the target document.</param>
    public sealed record Probe(
        PostgresFixture Postgres,
        IEmbeddingProvider Embeddings,
        ILoggerFactory LoggerFactory,
        CapturingLoggerProvider Logs,
        TestUser Caller,
        Guid DocumentId,
        Guid CollectionId,
        string Canary);
}
