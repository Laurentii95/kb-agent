using AwesomeAssertions;
using Backend.Application.Documents.GetDocument;
using Backend.Application.Tests.Collections;
using Backend.Domain.Collections;
using Backend.Domain.Documents;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Documents.GetDocument;

public sealed class GetDocumentHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private CollectionCaller Caller => new(_host);

    [Fact]
    public async Task Returns_a_document_of_a_collection_the_caller_has_a_grant_on()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);
        var collection = await postgres.CreateCollectionAsync(owner, [(member, GrantLevel.Viewer)]);
        var document = await postgres.CreateDocumentAsync(owner, collection, name: "Contract.pdf");

        var result = await Caller.SendAsAsync(member, new GetDocumentQuery(document.Id));

        result.Value.Should().BeEquivalentTo(new { document.Id, Name = "Contract.pdf", Access = GrantLevel.Viewer });
    }

    [Fact]
    public async Task Returns_the_failure_reason_when_the_ingestion_failed()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);
        var document = await postgres.CreateDocumentAsync(owner, collection);
        await postgres.SetDocumentStatusAsync(document, DocumentStatus.Failed, DocumentFailureReason.NoText);

        var result = await Caller.SendAsAsync(owner, new GetDocumentQuery(document.Id));

        result.Value.Should().BeEquivalentTo(new { Status = DocumentStatus.Failed, FailureReason = DocumentFailureReason.NoText });
    }

    [Fact]
    public async Task Fails_as_not_found_when_the_caller_has_no_grant_on_the_collection()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);
        var document = await postgres.CreateDocumentAsync(owner, collection);

        var result = await Caller.SendAsAsync(member, new GetDocumentQuery(document.Id));

        result.Error.Should().Be(DocumentErrors.NotFound);
    }

    [Fact]
    public async Task Fails_as_not_found_when_the_document_belongs_to_another_tenant()
    {
        var owner = await postgres.CreateTenantAsync();
        var other = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(other, [(other, GrantLevel.Manager)]);
        var document = await postgres.CreateDocumentAsync(other, collection);

        var result = await Caller.SendAsAsync(owner, new GetDocumentQuery(document.Id));

        result.Error.Should().Be(DocumentErrors.NotFound);
    }

    [Fact]
    public async Task Fails_as_not_found_when_the_document_does_not_exist()
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new GetDocumentQuery(Guid.CreateVersion7()));

        result.Error.Should().Be(DocumentErrors.NotFound);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
