using AwesomeAssertions;
using Backend.Application.Documents.FailDocumentIngestion;
using Backend.Domain.Documents;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Documents.FailDocumentIngestion;

public sealed class FailDocumentIngestionHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _jobs = new(postgres, jobEmbeddings: new FakeEmbeddingProvider());

    private readonly DatabaseRecords _records = new(postgres);

    public ValueTask DisposeAsync() => _jobs.DisposeAsync();

    [Theory]
    [InlineData(DocumentStatus.Pending)]
    [InlineData(DocumentStatus.Processing)]
    public async Task Marks_a_document_not_yet_ingested_failed(DocumentStatus status)
    {
        var (owner, document) = await CreateDocumentAsync(status);

        await _jobs.RunJobAsync(new FailDocumentIngestionCommand(owner.ActiveTenantId, document.Id));

        (await _records.IngestionOfAsync(document.Id)).Should().Equal(
            (DocumentStatus.Failed, (DocumentLanguage?)null, DocumentFailureReason.ProcessingFailed));
        _jobs.StatusNotifier.Of(document.Id).Should().Equal((DocumentStatus.Failed, DocumentFailureReason.ProcessingFailed));
    }

    [Fact]
    public async Task Leaves_a_ready_document_ready()
    {
        var (owner, document) = await CreateDocumentAsync(DocumentStatus.Ready);

        await _jobs.RunJobAsync(new FailDocumentIngestionCommand(owner.ActiveTenantId, document.Id));

        (await _records.IngestionOfAsync(document.Id)).Single().Status.Should().Be(DocumentStatus.Ready);
        _jobs.StatusNotifier.Of(document.Id).Should().BeEmpty();
    }

    private async Task<(TestUser Owner, Document Document)> CreateDocumentAsync(DocumentStatus status)
    {
        var owner = await postgres.CreateTenantAsync();
        var document = await postgres.CreateDocumentAsync(owner, await postgres.CreateCollectionAsync(owner));
        await postgres.SetDocumentStatusAsync(document, status);
        return (owner, document);
    }
}
