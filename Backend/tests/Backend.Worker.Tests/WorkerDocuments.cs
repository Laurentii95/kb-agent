using System.Text;
using Backend.Application.Common.Abstractions;
using Backend.Application.Documents.IngestDocument;
using Backend.Domain.Collections;
using Backend.Domain.Documents;
using Backend.Domain.Tenants;
using Backend.Infrastructure.Queue;
using Backend.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Worker.Tests;

/// <summary>Uploads documents to the database and the bucket of a test worker, as the upload use case does, and waits for their ingestion.</summary>
public sealed class WorkerDocuments
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    private static readonly TimeSpan PollingInterval = TimeSpan.FromMilliseconds(200);

    private readonly WorkerFactory _factory;

    private readonly PostgresFixture _postgres;

    public WorkerDocuments(WorkerFactory factory, PostgresFixture postgres)
    {
        _factory = factory;
        _postgres = postgres;
    }

    /// <summary>Stores a text document in a new tenant, with its file and its queued ingestion job.</summary>
    /// <param name="text">The text of the document.</param>
    /// <returns>The new document, in <see cref="DocumentStatus.Pending"/> status.</returns>
    public async Task<Document> UploadTextAsync(string text)
    {
        var tenant = Tenant.Create($"Tenant {Guid.CreateVersion7()}", DateTimeOffset.UnixEpoch);
        var owner = new TestUser { TenantId = tenant.Id, TenantRole = TenantRole.Owner };
        var collection = Collection.Create(tenant.Id, "Collection", null, owner.Id, DateTimeOffset.UnixEpoch);
        var content = Encoding.UTF8.GetBytes(text);
        var document = Document.Create(tenant.Id, collection.Id, "notes.txt", DocumentFormat.Text, content.Length, owner.Id, DateTimeOffset.UnixEpoch);

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<IObjectStorage>().PutAsync(
                document.StorageKey, new MemoryStream(content), DocumentFormats.ContentTypeOf(document.Format), TestContext.Current.CancellationToken);
        }

        await using var context = _postgres.CreateDbContext(_factory.ConnectionString, owner);
        context.Tenants.Add(tenant);
        context.Collections.Add(collection);
        context.Documents.Add(document);
        new JobQueue(context, TimeProvider.System).Enqueue(new IngestDocumentCommand(tenant.Id, document.Id));
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return document;
    }

    /// <summary>Waits until the ingestion of a document has ended, ready or failed.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The final status of the document and the reason of its failure, if any.</returns>
    public async Task<(DocumentStatus Status, DocumentFailureReason? FailureReason)> WaitForIngestionAsync(Document document)
    {
        var deadline = TimeProvider.System.GetUtcNow() + Timeout;
        while (TimeProvider.System.GetUtcNow() < deadline)
        {
            var state = await ReadAsync(document);
            if (state.Status is DocumentStatus.Ready or DocumentStatus.Failed)
            {
                return state;
            }

            await Task.Delay(PollingInterval, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException($"The ingestion of document {document.Id} did not end within {Timeout}.");
    }

    private async Task<(DocumentStatus Status, DocumentFailureReason? FailureReason)> ReadAsync(Document document)
    {
        var owner = new TestUser { TenantId = document.TenantId };
        await using var context = _postgres.CreateDbContext(_factory.ConnectionString, owner);
        var stored = await context.Documents.FindAsync([document.Id], TestContext.Current.CancellationToken)
            ?? throw new InvalidOperationException($"Document {document.Id} does not exist.");
        return (stored.Status, stored.FailureReason);
    }
}
