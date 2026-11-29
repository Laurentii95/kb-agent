using AwesomeAssertions;
using Backend.Application.Common.Paging;
using Backend.Application.Documents;
using Backend.Application.Documents.SearchDocuments;
using Backend.Application.Tests.Collections;
using Backend.Domain.Collections;
using Backend.Domain.Common;
using Backend.Domain.Documents;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Documents.SearchDocuments;

public sealed class SearchDocumentsHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private static readonly PageRequest FirstPage = new(PageRequest.DefaultOffset, PageRequest.DefaultLimit);

    private readonly ApplicationHost _host = new(postgres);

    private CollectionCaller Caller => new(_host);

    [Fact]
    public async Task Returns_only_the_documents_of_the_requested_collection()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);
        var otherCollection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);
        await postgres.CreateDocumentAsync(owner, collection, name: "Mine.pdf");
        await postgres.CreateDocumentAsync(owner, otherCollection, name: "Other.pdf");

        var result = await Caller.SendAsAsync(owner, Query(collection.Id));

        Names(result).Should().Equal("Mine.pdf");
    }

    [Fact]
    public async Task Sorts_by_newest_first_when_no_order_is_requested()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);
        await postgres.CreateDocumentAsync(owner, collection, name: "Old.pdf", createdAt: DateTimeOffset.UnixEpoch);
        await postgres.CreateDocumentAsync(owner, collection, name: "New.pdf", createdAt: DateTimeOffset.UnixEpoch.AddDays(1));

        var result = await Caller.SendAsAsync(owner, Query(collection.Id));

        Names(result).Should().Equal("New.pdf", "Old.pdf");
    }

    [Fact]
    public async Task Sorts_by_name_when_requested()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);
        await postgres.CreateDocumentAsync(owner, collection, name: "Beta.pdf");
        await postgres.CreateDocumentAsync(owner, collection, name: "Alpha.pdf");

        var result = await Caller.SendAsAsync(owner, Query(collection.Id) with { Sort = DocumentSort.NameAsc });

        Names(result).Should().Equal("Alpha.pdf", "Beta.pdf");
    }

    [Fact]
    public async Task Filters_by_a_text_the_name_contains_ignoring_case_and_by_status()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);
        var ready = await postgres.CreateDocumentAsync(owner, collection, name: "Supplier contract.pdf");
        await postgres.CreateDocumentAsync(owner, collection, name: "Customer contract.pdf");
        await postgres.CreateDocumentAsync(owner, collection, name: "Invoice.pdf");
        await postgres.SetDocumentStatusAsync(ready, DocumentStatus.Ready);

        var result = await Caller.SendAsAsync(
            owner, Query(collection.Id) with { Search = "CONTRACT", Status = [DocumentStatus.Ready, DocumentStatus.Failed] });

        Names(result).Should().Equal("Supplier contract.pdf");
    }

    [Fact]
    public async Task Fails_as_not_found_when_the_caller_has_no_grant_on_the_collection()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);
        await postgres.CreateDocumentAsync(owner, collection);

        var result = await Caller.SendAsAsync(member, Query(collection.Id));

        result.Error.Should().Be(CollectionErrors.NotFound);
    }

    [Fact]
    public async Task Fails_when_a_status_does_not_exist()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);

        var result = await Caller.SendAsAsync(owner, Query(collection.Id) with { Status = [(DocumentStatus)99] });

        result.Error.Fields.Should().Equal(new FieldError("Status[0]", DocumentErrors.StatusInvalidCode));
    }

    private static SearchDocumentsQuery Query(Guid collectionId) => new(collectionId, null, null, FirstPage);

    private static IEnumerable<string> Names(Result<PagedResult<DocumentDto>> result) =>
        result.Value.Items.Select(document => document.Name);

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
