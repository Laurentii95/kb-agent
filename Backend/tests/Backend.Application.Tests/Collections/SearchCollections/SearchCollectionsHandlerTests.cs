using AwesomeAssertions;
using Backend.Application.Collections;
using Backend.Application.Collections.SearchCollections;
using Backend.Application.Common.Paging;
using Backend.Domain.Collections;
using Backend.Domain.Common;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Collections.SearchCollections;

public sealed class SearchCollectionsHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private static readonly PageRequest FirstPage = new(PageRequest.DefaultOffset, PageRequest.DefaultLimit);

    private readonly ApplicationHost _host = new(postgres);

    private CollectionCaller Caller => new(_host);

    [Fact]
    public async Task Returns_only_the_collections_the_caller_has_a_grant_on()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);
        var granted = await postgres.CreateCollectionAsync(owner, [(member, GrantLevel.Viewer)]);
        await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)]);

        var result = await Caller.SendAsAsync(member, new SearchCollectionsQuery(null, FirstPage));

        result.Value.Items.Select(collection => (collection.Id, collection.Access)).Should().Equal((granted.Id, GrantLevel.Viewer));
    }

    [Fact]
    public async Task Returns_no_collection_when_the_caller_is_no_longer_a_member()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);
        await postgres.CreateCollectionAsync(owner, [(member, GrantLevel.Manager)]);
        await postgres.RemoveMembershipsAsync(member.Id);

        var result = await Caller.SendAsAsync(member, new SearchCollectionsQuery(null, FirstPage));

        result.Value.Should().BeEquivalentTo(new { Items = Array.Empty<CollectionDto>(), TotalCount = 0 });
    }

    [Fact]
    public async Task Filters_by_a_text_the_name_contains_ignoring_case()
    {
        var owner = await postgres.CreateTenantAsync();
        await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)], name: "Supplier contracts");
        await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)], name: "Invoices");

        var result = await Caller.SendAsAsync(owner, new SearchCollectionsQuery("CONTRACT", FirstPage));

        Names(result).Should().Equal("Supplier contracts");
    }

    [Fact]
    public async Task Sorts_by_name_when_no_order_is_requested()
    {
        var owner = await postgres.CreateTenantAsync();
        await CreateNamedAsync(owner, "Beta", "Alpha", "Gamma");

        var result = await Caller.SendAsAsync(owner, new SearchCollectionsQuery(null, FirstPage));

        Names(result).Should().Equal("Alpha", "Beta", "Gamma");
    }

    [Fact]
    public async Task Sorts_by_creation_date_when_requested()
    {
        var owner = await postgres.CreateTenantAsync();
        await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)], name: "Old", createdAt: DateTimeOffset.UnixEpoch);
        await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)], name: "New", createdAt: DateTimeOffset.UnixEpoch.AddDays(1));

        var result = await Caller.SendAsAsync(owner, new SearchCollectionsQuery(null, FirstPage, CollectionSort.CreatedAtDesc));

        Names(result).Should().Equal("New", "Old");
    }

    [Fact]
    public async Task Returns_the_requested_page_with_the_total_count()
    {
        var owner = await postgres.CreateTenantAsync();
        await CreateNamedAsync(owner, "Alpha", "Beta", "Gamma");

        var result = await Caller.SendAsAsync(owner, new SearchCollectionsQuery(null, new PageRequest(1, 1)));

        result.Value.Should().BeEquivalentTo(new { TotalCount = 3, Offset = 1, Limit = 1 });
        Names(result).Should().Equal("Beta");
    }

    [Fact]
    public async Task Fails_with_the_invalid_fields_when_the_page_is_out_of_range()
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new SearchCollectionsQuery(null, new PageRequest(-1, PageRequest.MaxLimit + 1)));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(PageRequest.Offset), CommonErrors.OffsetInvalidCode),
            new FieldError(nameof(PageRequest.Limit), CommonErrors.LimitInvalidCode));
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private static IEnumerable<string> Names(Result<PagedResult<CollectionDto>> result) =>
        result.Value.Items.Select(collection => collection.Name);

    private async Task CreateNamedAsync(TestUser owner, params string[] names)
    {
        foreach (var name in names)
        {
            await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Manager)], name: name);
        }
    }
}
