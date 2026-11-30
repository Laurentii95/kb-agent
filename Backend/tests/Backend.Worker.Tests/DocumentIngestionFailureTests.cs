using AwesomeAssertions;
using Backend.Domain.Documents;
using Backend.Testing;
using Xunit;

namespace Backend.Worker.Tests;

public sealed class DocumentIngestionFailureTests(WorkerFactory factory, PostgresFixture postgres) : IClassFixture<WorkerFactory>
{
    private readonly WorkerDocuments _documents = new(factory, postgres);

    [Fact]
    public async Task Marks_the_document_failed_after_the_last_attempt_when_the_embedding_server_stays_unavailable()
    {
        factory.Embeddings.Unavailable = true;
        _ = factory.Services;
        var document = await _documents.UploadTextAsync("The contract with the supplier must be terminated with ninety days of notice.");

        var state = await _documents.WaitForIngestionAsync(document);

        state.Should().Be((DocumentStatus.Failed, DocumentFailureReason.ProcessingFailed));
    }
}
