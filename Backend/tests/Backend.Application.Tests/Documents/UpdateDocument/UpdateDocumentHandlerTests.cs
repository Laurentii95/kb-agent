using AwesomeAssertions;
using Backend.Application.Documents.GetDocument;
using Backend.Application.Documents.UpdateDocument;
using Backend.Application.Tests.Collections;
using Backend.Domain.Audit;
using Backend.Domain.Collections;
using Backend.Domain.Common;
using Backend.Domain.Documents;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Documents.UpdateDocument;

public sealed class UpdateDocumentHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private CollectionCaller Caller => new(_host);

    [Fact]
    public async Task Renames_the_document_and_records_it()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);
        var document = await postgres.CreateDocumentAsync(owner, collection);
        var read = await ReadVersionAsync(owner, document);

        var result = await Caller.SendAsAsync(owner, new UpdateDocumentCommand(document.Id, "  Signed contract.pdf ", read));

        result.Value.Name.Should().Be("Signed contract.pdf");
        (await _records.DocumentAsync(document.Id)).Single().Name.Should().Be("Signed contract.pdf");
        (await _records.AuditEventsOfAsync(owner.ActiveTenantId)).Should().Equal(
            (AuditAction.DocumentRenamed, AuditActorType.User, owner.Id));
    }

    [Fact]
    public async Task Fails_with_a_conflict_when_the_document_changed_after_it_was_read()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);
        var document = await postgres.CreateDocumentAsync(owner, collection);
        var read = await ReadVersionAsync(owner, document);
        await Caller.SendAsAsync(owner, new UpdateDocumentCommand(document.Id, "First.pdf", read));

        var result = await Caller.SendAsAsync(owner, new UpdateDocumentCommand(document.Id, "Second.pdf", read));

        result.Error.Should().Be(CommonErrors.ConcurrencyConflict);
    }

    [Fact]
    public async Task Fails_as_forbidden_when_the_caller_is_a_viewer_of_the_collection()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);
        var collection = await postgres.CreateCollectionAsync(owner, [(member, GrantLevel.Viewer)]);
        var document = await postgres.CreateDocumentAsync(owner, collection);

        var result = await Caller.SendAsAsync(member, new UpdateDocumentCommand(document.Id, "New.pdf", 0));

        result.Error.Should().Be(DocumentErrors.EditForbidden);
    }

    [Fact]
    public async Task Fails_as_not_found_when_the_caller_has_no_grant_on_the_collection()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner);
        var document = await postgres.CreateDocumentAsync(owner, collection);

        var result = await Caller.SendAsAsync(owner, new UpdateDocumentCommand(document.Id, "New.pdf", 0));

        result.Error.Should().Be(DocumentErrors.NotFound);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Fails_when_the_name_is_blank(string name)
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new UpdateDocumentCommand(Guid.CreateVersion7(), name, 0));

        result.Error.Fields.Should().Equal(new FieldError("Name", DocumentErrors.NameInvalidCode));
    }

    [Fact]
    public async Task Fails_when_the_name_is_too_long()
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(
            owner, new UpdateDocumentCommand(Guid.CreateVersion7(), new string('a', Document.NameMaxLength + 1), 0));

        result.Error.Fields.Should().Equal(new FieldError("Name", DocumentErrors.NameInvalidCode));
    }

    private async Task<uint> ReadVersionAsync(TestUser user, Document document) =>
        (await Caller.SendAsAsync(user, new GetDocumentQuery(document.Id))).Value.Version;

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
