using AwesomeAssertions;
using Backend.Application.Documents.DeleteDocument;
using Backend.Application.Documents.UploadDocument;
using Backend.Application.Tests.Collections;
using Backend.Domain.Audit;
using Backend.Domain.Collections;
using Backend.Domain.Documents;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Documents.DeleteDocument;

public sealed class DeleteDocumentHandlerTests(PostgresFixture postgres, SeaweedFsFixture seaweedFs) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres, seaweedFs);

    private readonly DatabaseRecords _records = new(postgres);

    private CollectionCaller Caller => new(_host);

    [Fact]
    public async Task Deletes_the_document_and_its_file()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);
        var uploaded = await Caller.SendAsAsync(
            owner, new UploadDocumentCommand(collection.Id, DocumentFiles.Create("a.pdf", DocumentFiles.PdfContent)));
        var storageKey = (await _records.DocumentAsync(uploaded.Value.Id)).Single().StorageKey;

        var result = await Caller.SendAsAsync(owner, new DeleteDocumentCommand(uploaded.Value.Id));

        result.IsSuccess.Should().BeTrue();
        (await _records.DocumentAsync(uploaded.Value.Id)).Should().BeEmpty();
        (await seaweedFs.ReadFileAsync(storageKey)).Should().BeNull();
    }

    [Fact]
    public async Task Records_the_deletion()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);
        var document = await postgres.CreateDocumentAsync(owner, collection);

        await Caller.SendAsAsync(owner, new DeleteDocumentCommand(document.Id));

        (await _records.AuditEventsOfAsync(owner.ActiveTenantId)).Should().Equal(
            (AuditAction.DocumentDeleted, AuditActorType.User, owner.Id));
    }

    [Fact]
    public async Task Fails_as_forbidden_when_the_caller_is_a_viewer_of_the_collection()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);
        var collection = await postgres.CreateCollectionAsync(owner, [(member, GrantLevel.Viewer)]);
        var document = await postgres.CreateDocumentAsync(owner, collection);

        var result = await Caller.SendAsAsync(member, new DeleteDocumentCommand(document.Id));

        result.Error.Should().Be(DocumentErrors.EditForbidden);
        (await _records.DocumentAsync(document.Id)).Should().HaveCount(1);
    }

    [Fact]
    public async Task Fails_as_not_found_when_the_caller_has_no_grant_on_the_collection()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner);
        var document = await postgres.CreateDocumentAsync(owner, collection);

        var result = await Caller.SendAsAsync(owner, new DeleteDocumentCommand(document.Id));

        result.Error.Should().Be(DocumentErrors.NotFound);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
