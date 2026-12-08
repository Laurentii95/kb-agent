using AwesomeAssertions;
using Backend.Application.Common.Paging;
using Backend.Application.Members;
using Backend.Application.Members.SearchMembers;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Members.SearchMembers;

public sealed class SearchMembersHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private MemberScenarios Members => new(_host, postgres, new DatabaseRecords(postgres));

    [Fact]
    public async Task Returns_the_members_with_what_the_owner_can_do_on_each()
    {
        var owner = await Members.CreateTenantAsync();
        var admin = await Members.AddMemberAsync(owner, TenantRole.Admin);

        var result = await Members.SendAsAsync(owner, Search(sort: MemberSort.JoinedAtAsc));

        result.Value.Items.Should().BeEquivalentTo(
            [
                new { owner.Email, Role = TenantRole.Owner, CanChangeRole = false, CanRemove = false, CanTransferOwnership = false, CanChangeLlmAccess = false },
                new { admin.Email, Role = TenantRole.Admin, CanChangeRole = true, CanRemove = true, CanTransferOwnership = true, CanChangeLlmAccess = true },
            ],
            options => options.WithStrictOrdering());
        result.Value.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task Lets_an_administrator_manage_the_other_members_but_not_the_owner_or_the_ownership()
    {
        var owner = await Members.CreateTenantAsync();
        var admin = await Members.AddMemberAsync(owner, TenantRole.Admin);
        var member = await Members.AddMemberAsync(owner);

        var result = await Members.SendAsAsync(admin, Search(sort: MemberSort.JoinedAtAsc));

        result.Value.Items.Select(item => (item.Id, item.CanChangeRole, item.CanRemove, item.CanTransferOwnership))
            .Should().BeEquivalentTo(
            [
                (owner.MembershipId, false, false, false),
                (admin.MembershipId, false, false, false),
                (member.MembershipId, true, true, false),
            ]);
    }

    [Fact]
    public async Task Filters_by_role_and_address_and_sorts_by_address()
    {
        var owner = await Members.CreateTenantAsync();
        var first = await Members.AddMemberAsync(owner);
        var second = await Members.AddMemberAsync(owner);
        await Members.AddMemberAsync(owner, TenantRole.Admin);

        var byRole = await Members.SendAsAsync(owner, Search([TenantRole.Member], sort: MemberSort.EmailDesc));
        var byAddress = await Members.SendAsAsync(owner, Search(search: $"  {first.Email.ToUpperInvariant()} "));

        byRole.Value.Items.Select(item => item.Email).Should().Equal(
            new[] { first.Email, second.Email }.OrderDescending(StringComparer.Ordinal));
        byAddress.Value.Items.Select(item => item.Id).Should().Equal(first.MembershipId);
    }

    [Fact]
    public async Task Fails_when_the_role_filter_is_unknown()
    {
        var owner = await Members.CreateTenantAsync();

        var result = await Members.SendAsAsync(owner, Search([(TenantRole)99]));

        result.Error.Fields.Select(field => field.Code).Should().Equal(MembershipErrors.RoleFilterInvalidCode);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_a_member()
    {
        var owner = await Members.CreateTenantAsync();
        var member = await Members.AddMemberAsync(owner);

        var result = await Members.SendAsAsync(member, Search());

        result.Error.Should().Be(MembershipErrors.ManageForbidden);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(Search());

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private static SearchMembersQuery Search(
        IReadOnlyList<TenantRole>? role = null, string? search = null, MemberSort sort = SearchMembersQuery.DefaultSort) =>
        new(role, search, new PageRequest(PageRequest.DefaultOffset, PageRequest.DefaultLimit), sort);
}
