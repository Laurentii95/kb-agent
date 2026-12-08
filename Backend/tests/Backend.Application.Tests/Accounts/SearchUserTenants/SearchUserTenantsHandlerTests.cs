using AwesomeAssertions;
using Backend.Application.Accounts;
using Backend.Application.Accounts.SearchUserTenants;
using Backend.Application.Common.Paging;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Accounts.SearchUserTenants;

public sealed class SearchUserTenantsHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Returns_every_tenant_of_the_user_with_the_role_there_sorted_by_name()
    {
        var user = await postgres.CreateTenantAsync();
        var other = await postgres.CreateTenantAsync();
        await postgres.AddMembershipAsync(other, user.Id, TenantRole.Admin);
        await postgres.CreateTenantAsync();

        var result = await SendAsAsync(user, Search());

        result.Value.Items.Should().Equal(await TenantsOfAsync(user.Id));
        result.Value.Items.Select(tenant => (tenant.TenantId, tenant.Role)).Should().BeEquivalentTo(
            [(user.ActiveTenantId, TenantRole.Owner), (other.ActiveTenantId, TenantRole.Admin)]);
        result.Value.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task Filters_by_name_and_sorts_by_name_descending()
    {
        var user = await postgres.CreateTenantAsync();
        var other = await postgres.CreateTenantAsync();
        await postgres.AddMembershipAsync(other, user.Id);
        var tenants = await TenantsOfAsync(user.Id);
        var otherName = tenants.Single(tenant => tenant.TenantId == other.ActiveTenantId).Name;

        var descending = await SendAsAsync(user, Search(sort: UserTenantSort.NameDesc));
        var byName = await SendAsAsync(user, Search(search: $"  {otherName.ToUpperInvariant()} "));

        descending.Value.Items.Should().Equal(tenants.AsEnumerable().Reverse());
        byName.Value.Items.Select(tenant => tenant.TenantId).Should().Equal(other.ActiveTenantId);
    }

    [Fact]
    public async Task Fails_when_the_sort_is_unknown()
    {
        var user = await postgres.CreateTenantAsync();

        var result = await SendAsAsync(user, Search(sort: (UserTenantSort)99));

        result.Error.Fields.Select(field => field.Code).Should().Equal(CommonErrors.SortInvalidCode);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(Search());

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private static SearchUserTenantsQuery Search(string? search = null, UserTenantSort sort = SearchUserTenantsQuery.DefaultSort) =>
        new(search, new PageRequest(PageRequest.DefaultOffset, PageRequest.DefaultLimit), sort);

    private async Task<Result<PagedResult<UserTenant>>> SendAsAsync(TestUser user, SearchUserTenantsQuery query) =>
        (await _host.SendInRequestAsync(
            query, AccountScenarios.SignedIn(user.Id, user.ActiveTenantId, TenantRole.Owner))).Response;

    private async Task<List<UserTenant>> TenantsOfAsync(Guid userId) =>
        (await _records.MembershipsOfAsync(userId))
        .Select(membership => new UserTenant { TenantId = membership.TenantId, Name = membership.TenantName, Role = membership.Role })
        .OrderBy(tenant => tenant.Name, StringComparer.Ordinal)
        .ToList();
}
