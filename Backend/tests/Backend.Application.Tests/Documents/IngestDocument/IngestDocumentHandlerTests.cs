using AwesomeAssertions;
using Backend.Application.Documents.IngestDocument;
using Backend.Application.Documents.UploadDocument;
using Backend.Application.Tests.Collections;
using Backend.Domain.Collections;
using Backend.Domain.Documents;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Documents.IngestDocument;

public sealed class IngestDocumentHandlerTests(PostgresFixture postgres, SeaweedFsFixture seaweedFs) : IAsyncDisposable
{
    private const string EnglishText =
        "The contract with the supplier must be terminated with at least ninety days of notice.\n\nNotice is sent by registered letter.";

    private readonly ApplicationHost _host = new(postgres, seaweedFs);

    private readonly FakeEmbeddingProvider _embeddings = new();

    private readonly DatabaseRecords _records = new(postgres);

    private ApplicationHost? _jobs;

    private ApplicationHost Jobs => _jobs ??= new ApplicationHost(postgres, seaweedFs, _embeddings);

    [Fact]
    public async Task Stores_the_chunks_of_the_document_and_marks_it_ready_in_its_language()
    {
        var (owner, document) = await UploadAsync(DocumentFiles.Text("contract.md", EnglishText));

        await Jobs.RunJobAsync(new IngestDocumentCommand(owner.ActiveTenantId, document));

        (await _records.IngestionOfAsync(document)).Should().Equal((DocumentStatus.Ready, DocumentLanguage.English, (DocumentFailureReason?)null));
        (await _records.ChunksOfAsync(document)).Should().ContainSingle().Which.Should().Be(
            (0, (int?)null, EnglishText, FakeEmbeddingProvider.FakeModel, 1024));
    }

    [Fact]
    public async Task Notifies_the_processing_and_ready_statuses()
    {
        var (owner, document) = await UploadAsync(DocumentFiles.Text("contract.md", EnglishText));

        await Jobs.RunJobAsync(new IngestDocumentCommand(owner.ActiveTenantId, document));

        Jobs.StatusNotifier.Of(document).Should().Equal(
            (DocumentStatus.Processing, (DocumentFailureReason?)null), (DocumentStatus.Ready, (DocumentFailureReason?)null));
    }

    [Fact]
    public async Task Notifies_the_failure_reason_of_a_document_that_cannot_be_ingested()
    {
        var (owner, document) = await UploadAsync(DocumentFiles.Text("empty.txt", " \n\n \n"));

        await Jobs.RunJobAsync(new IngestDocumentCommand(owner.ActiveTenantId, document));

        Jobs.StatusNotifier.Of(document).Should().Equal(
            (DocumentStatus.Processing, (DocumentFailureReason?)null), (DocumentStatus.Failed, DocumentFailureReason.NoText));
    }

    [Fact]
    public async Task Marks_a_damaged_document_failed_as_unreadable()
    {
        var (owner, document) = await UploadAsync(DocumentFiles.Create("damaged.pdf", DocumentFiles.PdfContent));

        await Jobs.RunJobAsync(new IngestDocumentCommand(owner.ActiveTenantId, document));

        (await _records.IngestionOfAsync(document)).Should().Equal((DocumentStatus.Failed, (DocumentLanguage?)null, DocumentFailureReason.Unreadable));
    }

    [Fact]
    public async Task Marks_a_document_without_text_failed()
    {
        var (owner, document) = await UploadAsync(DocumentFiles.Text("empty.txt", " \n\n \n"));

        await Jobs.RunJobAsync(new IngestDocumentCommand(owner.ActiveTenantId, document));

        (await _records.IngestionOfAsync(document)).Should().Equal((DocumentStatus.Failed, (DocumentLanguage?)null, DocumentFailureReason.NoText));
    }

    [Fact]
    public async Task Marks_a_document_failed_when_its_file_is_missing()
    {
        var owner = await postgres.CreateTenantAsync();
        var document = await postgres.CreateDocumentAsync(owner, await postgres.CreateCollectionAsync(owner));

        await Jobs.RunJobAsync(new IngestDocumentCommand(owner.ActiveTenantId, document.Id));

        (await _records.IngestionOfAsync(document.Id)).Should().Equal((DocumentStatus.Failed, (DocumentLanguage?)null, DocumentFailureReason.FileMissing));
    }

    [Fact]
    public async Task Throws_and_leaves_the_document_processing_when_the_embedding_server_is_unavailable()
    {
        var (owner, document) = await UploadAsync(DocumentFiles.Text("contract.md", EnglishText));
        _embeddings.Unavailable = true;

        var ingest = () => Jobs.RunJobAsync(new IngestDocumentCommand(owner.ActiveTenantId, document));

        await ingest.Should().ThrowAsync<HttpRequestException>();
        (await _records.IngestionOfAsync(document)).Should().Equal((DocumentStatus.Processing, (DocumentLanguage?)null, (DocumentFailureReason?)null));
        (await _records.ChunksOfAsync(document)).Should().BeEmpty();
    }

    [Fact]
    public async Task Ingests_again_a_document_whose_previous_attempt_was_interrupted()
    {
        var (owner, document) = await UploadAsync(DocumentFiles.Text("contract.md", EnglishText));
        _embeddings.Unavailable = true;
        var interrupted = () => Jobs.RunJobAsync(new IngestDocumentCommand(owner.ActiveTenantId, document));
        await interrupted.Should().ThrowAsync<HttpRequestException>();
        _embeddings.Unavailable = false;

        await Jobs.RunJobAsync(new IngestDocumentCommand(owner.ActiveTenantId, document));

        (await _records.IngestionOfAsync(document)).Single().Status.Should().Be(DocumentStatus.Ready);
        (await _records.ChunksOfAsync(document)).Should().ContainSingle();
    }

    [Fact]
    public async Task Does_nothing_when_the_document_was_deleted()
    {
        var owner = await postgres.CreateTenantAsync();

        var ingest = () => Jobs.RunJobAsync(new IngestDocumentCommand(owner.ActiveTenantId, Guid.CreateVersion7()));

        await ingest.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Does_not_see_the_document_from_another_tenant()
    {
        var (_, document) = await UploadAsync(DocumentFiles.Text("contract.md", EnglishText));
        var other = await postgres.CreateTenantAsync();

        await Jobs.RunJobAsync(new IngestDocumentCommand(other.ActiveTenantId, document));

        (await _records.IngestionOfAsync(document)).Single().Status.Should().Be(DocumentStatus.Pending);
    }

    public async ValueTask DisposeAsync()
    {
        await _host.DisposeAsync();
        if (_jobs is not null)
        {
            await _jobs.DisposeAsync();
        }
    }

    private async Task<(TestUser Owner, Guid Document)> UploadAsync(UploadedFile file)
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);
        var result = await new CollectionCaller(_host).SendAsAsync(owner, new UploadDocumentCommand(collection.Id, file));
        return (owner, result.Value.Id);
    }
}
