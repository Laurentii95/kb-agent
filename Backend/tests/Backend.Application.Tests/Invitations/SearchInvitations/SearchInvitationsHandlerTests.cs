using AwesomeAssertions;
using Backend.Application.Common.Paging;
using Backend.Application.Invitations;
using Backend.Application.Invitations.RevokeInvitation;
using Backend.Application.Invitations.SearchInvitations;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Invitations.SearchInvitations;

public sealed class SearchInvitationsHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private static readonly PageRequest FirstPage = new(PageRequest.DefaultOffset, PageRequest.DefaultLimit);

    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private InvitationScenarios Invitations => new(_host, _records);

    [Fact]
    public async Task Returns_the_invitations_of_the_tenant_newest_first_with_their_state()
    {
        var owner = await postgres.CreateTenantAsync();
        var (older, _) = await Invitations.InviteAsync(owner);
        var (newer, _) = await Invitations.InviteAsync(owner, role: TenantRole.Admin);
        await Invitations.InviteAsync(await postgres.CreateTenantAsync());

        var result = await Invitations.SendAsAsync(owner, new SearchInvitationsQuery(null, null, FirstPage));

        result.Value.Items.Select(invitation => (invitation.Id, invitation.Role, invitation.Status)).Should().Equal(
            (newer.Id, TenantRole.Admin, InvitationStatus.Pending), (older.Id, TenantRole.Member, InvitationStatus.Pending));
        result.Value.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task Filters_by_state()
    {
        var owner = await postgres.CreateTenantAsync();
        var (pending, _) = await Invitations.InviteAsync(owner);
        var (revoked, _) = await Invitations.InviteAsync(owner);
        var (expired, _) = await Invitations.InviteAsync(owner);
        await Invitations.SendAsAsync(owner, new RevokeInvitationCommand(revoked.Id));
        await postgres.ExpireInvitationAsync(expired.Id);

        var result = await Invitations.SendAsAsync(
            owner, new SearchInvitationsQuery([InvitationStatus.Revoked, InvitationStatus.Expired], null, FirstPage, InvitationSort.CreatedAtAsc));

        result.Value.Items.Select(invitation => (invitation.Id, invitation.Status)).Should().Equal(
            (revoked.Id, InvitationStatus.Revoked), (expired.Id, InvitationStatus.Expired));
        (await Invitations.SendAsAsync(owner, new SearchInvitationsQuery([InvitationStatus.Pending], null, FirstPage)))
            .Value.Items.Select(invitation => invitation.Id).Should().Equal(pending.Id);
    }

    [Fact]
    public async Task Filters_by_a_text_the_address_contains_ignoring_case()
    {
        var owner = await postgres.CreateTenantAsync();
        var marker = Guid.CreateVersion7().ToString("N");
        var (found, _) = await Invitations.InviteAsync(owner, $"anna.{marker}@kb-agent.test");
        await Invitations.InviteAsync(owner);

        var result = await Invitations.SendAsAsync(
            owner, new SearchInvitationsQuery(null, $"ANNA.{marker}", FirstPage));

        result.Value.Items.Select(invitation => invitation.Id).Should().Equal(found.Id);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_a_member()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);

        var result = await Invitations.SendAsAsync(member, new SearchInvitationsQuery(null, null, FirstPage));

        result.Error.Should().Be(InvitationErrors.ManageForbidden);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(new SearchInvitationsQuery(null, null, FirstPage));

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    [Fact]
    public async Task Fails_with_the_invalid_fields_when_the_state_the_page_or_the_sort_are_invalid()
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Invitations.SendAsAsync(
            owner, new SearchInvitationsQuery([(InvitationStatus)99], null, new PageRequest(-1, 0), (InvitationSort)99));

        result.Error.Fields.Select(field => field.Code).Should().BeEquivalentTo(
            InvitationErrors.StatusInvalidCode, CommonErrors.OffsetInvalidCode, CommonErrors.LimitInvalidCode, CommonErrors.SortInvalidCode);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
