using AwesomeAssertions;
using Backend.Application.Documents.UploadDocument;
using Backend.Application.Tests.Collections;
using Backend.Domain.Audit;
using Backend.Domain.Collections;
using Backend.Domain.Common;
using Backend.Domain.Documents;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Documents.UploadDocument;

public sealed class UploadDocumentHandlerTests(PostgresFixture postgres, SeaweedFsFixture seaweedFs) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres, seaweedFs);

    private readonly DatabaseRecords _records = new(postgres);

    private CollectionCaller Caller => new(_host);

    [Fact]
    public async Task Stores_the_file_and_creates_a_pending_document()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);

        var result = await Caller.SendAsAsync(
            owner, new UploadDocumentCommand(collection.Id, DocumentFiles.Create("  Contract.pdf ", DocumentFiles.PdfContent)));

        result.Value.Should().BeEquivalentTo(new
        {
            CollectionId = collection.Id,
            Name = "Contract.pdf",
            Format = DocumentFormat.Pdf,
            SizeBytes = (long)DocumentFiles.PdfContent.Length,
            Status = DocumentStatus.Pending,
            Access = GrantLevel.Manager,
        });
        var stored = (await _records.DocumentAsync(result.Value.Id)).Single();
        stored.StorageKey.Should().Be($"documents/{owner.ActiveTenantId}/{result.Value.Id}");
        (await seaweedFs.ReadFileAsync(stored.StorageKey)).Should().Equal(DocumentFiles.PdfContent);
    }

    [Fact]
    public async Task Enqueues_the_ingestion_of_the_document_in_its_tenant()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);

        var result = await Caller.SendAsAsync(owner, new UploadDocumentCommand(collection.Id, DocumentFiles.Text("notes.md", "# Notes")));

        (await _records.QueuedIngestionsOfAsync(result.Value.Id)).Should().Equal(owner.ActiveTenantId);
    }

    [Fact]
    public async Task Records_the_upload()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);

        await Caller.SendAsAsync(owner, new UploadDocumentCommand(collection.Id, DocumentFiles.Text("notes.md", "# Notes")));

        (await _records.AuditEventsOfAsync(owner.ActiveTenantId)).Should().Equal(
            (AuditAction.DocumentUploaded, AuditActorType.User, owner.Id));
    }

    [Fact]
    public async Task Accepts_a_contributor_of_the_collection()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);
        var collection = await postgres.CreateCollectionAsync(owner, [(member, GrantLevel.Contributor)]);

        var result = await Caller.SendAsAsync(member, new UploadDocumentCommand(collection.Id, DocumentFiles.Text("a.txt", "text")));

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Fails_as_forbidden_when_the_caller_is_a_viewer_of_the_collection()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);
        var collection = await postgres.CreateCollectionAsync(owner, [(member, GrantLevel.Viewer)]);

        var result = await Caller.SendAsAsync(member, new UploadDocumentCommand(collection.Id, DocumentFiles.Text("a.txt", "text")));

        result.Error.Should().Be(DocumentErrors.EditForbidden);
    }

    [Fact]
    public async Task Fails_as_not_found_when_the_caller_has_no_grant_on_the_collection()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner);

        var result = await Caller.SendAsAsync(owner, new UploadDocumentCommand(collection.Id, DocumentFiles.Text("a.txt", "text")));

        result.Error.Should().Be(CollectionErrors.NotFound);
    }

    [Fact]
    public async Task Fails_as_not_found_when_the_collection_belongs_to_another_tenant()
    {
        var owner = await postgres.CreateTenantAsync();
        var other = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(other, [(other, GrantLevel.Manager)]);

        var result = await Caller.SendAsAsync(owner, new UploadDocumentCommand(collection.Id, DocumentFiles.Text("a.txt", "text")));

        result.Error.Should().Be(CollectionErrors.NotFound);
    }

    [Fact]
    public async Task Fails_when_no_file_is_sent()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);

        var result = await Caller.SendAsAsync(owner, new UploadDocumentCommand(collection.Id, null));

        result.Error.Fields.Should().Equal(new FieldError("File", DocumentErrors.FileRequiredCode));
    }

    [Theory]
    [InlineData("report.exe")]
    [InlineData("report")]
    [InlineData("report.doc")]
    public async Task Fails_when_the_format_is_not_supported(string name)
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);

        var result = await Caller.SendAsAsync(owner, new UploadDocumentCommand(collection.Id, DocumentFiles.Text(name, "text")));

        result.Error.Fields.Should().Equal(new FieldError("File", DocumentErrors.FormatUnsupportedCode));
    }

    [Fact]
    public async Task Fails_when_the_file_is_empty()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);

        var result = await Caller.SendAsAsync(owner, new UploadDocumentCommand(collection.Id, DocumentFiles.Create("a.txt", [])));

        result.Error.Fields.Should().Equal(new FieldError("File", DocumentErrors.FileSizeInvalidCode));
    }

    [Fact]
    public async Task Fails_when_the_file_is_larger_than_the_maximum_size()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);
        var file = new UploadedFile("a.txt", 50L * 1024 * 1024 + 1, new MemoryStream([1]));

        var result = await Caller.SendAsAsync(owner, new UploadDocumentCommand(collection.Id, file));

        result.Error.Fields.Should().Equal(new FieldError("File", DocumentErrors.FileSizeInvalidCode));
    }

    [Theory]
    [InlineData("contract.pdf")]
    [InlineData("contract.docx")]
    public async Task Fails_when_the_content_does_not_match_the_extension(string name)
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);

        var result = await Caller.SendAsAsync(owner, new UploadDocumentCommand(collection.Id, DocumentFiles.Text(name, "plain text")));

        result.Error.Fields.Should().Equal(new FieldError("File", DocumentErrors.ContentInvalidCode));
    }

    [Fact]
    public async Task Fails_when_a_text_file_holds_binary_content()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);

        var result = await Caller.SendAsAsync(owner, new UploadDocumentCommand(collection.Id, DocumentFiles.Create("a.txt", [65, 0, 66])));

        result.Error.Fields.Should().Equal(new FieldError("File", DocumentErrors.ContentInvalidCode));
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
