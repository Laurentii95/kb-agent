using AwesomeAssertions;
using Backend.Domain.Documents;
using Backend.Testing;
using Xunit;

namespace Backend.Worker.Tests;

public sealed class DocumentIngestionTests(WorkerFactory factory, PostgresFixture postgres) : IClassFixture<WorkerFactory>
{
    private readonly WorkerDocuments _documents = new(factory, postgres);

    [Fact]
    public async Task Ingests_a_queued_document_in_its_tenant_until_it_is_ready()
    {
        _ = factory.Services;
        var document = await _documents.UploadTextAsync("The contract with the supplier must be terminated with ninety days of notice.");

        var state = await _documents.WaitForIngestionAsync(document);

        state.Should().Be((DocumentStatus.Ready, (DocumentFailureReason?)null));
    }
}
