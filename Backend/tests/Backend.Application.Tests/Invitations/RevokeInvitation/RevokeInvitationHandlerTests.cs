using AwesomeAssertions;
using Backend.Application.Invitations.RevokeInvitation;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Invitations.RevokeInvitation;

public sealed class RevokeInvitationHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private InvitationScenarios Invitations => new(_host, _records);

    [Fact]
    public async Task Revokes_a_pending_invitation_and_records_it()
    {
        var owner = await postgres.CreateTenantAsync();
        var admin = await postgres.CreateMemberAsync(owner, TenantRole.Admin);
        var (invitation, _) = await Invitations.InviteAsync(owner);

        var result = await Invitations.SendAsAsync(admin, new RevokeInvitationCommand(invitation.Id));

        result.IsSuccess.Should().BeTrue();
        (await _records.InvitationAsync(invitation.Id)).Single().RevokedAt.Should().NotBeNull();
        (await _records.AuditEventsOfAsync(owner.ActiveTenantId)).Should().EndWith(
            (AuditAction.InvitationRevoked, AuditActorType.User, admin.Id));
    }

    [Fact]
    public async Task Fails_when_the_invitation_is_already_revoked()
    {
        var owner = await postgres.CreateTenantAsync();
        var (invitation, _) = await Invitations.InviteAsync(owner);
        await Invitations.SendAsAsync(owner, new RevokeInvitationCommand(invitation.Id));

        var result = await Invitations.SendAsAsync(owner, new RevokeInvitationCommand(invitation.Id));

        result.Error.Should().Be(InvitationErrors.NotPending);
    }

    [Fact]
    public async Task Fails_when_the_invitation_expired()
    {
        var owner = await postgres.CreateTenantAsync();
        var (invitation, _) = await Invitations.InviteAsync(owner);
        await postgres.ExpireInvitationAsync(invitation.Id);

        var result = await Invitations.SendAsAsync(owner, new RevokeInvitationCommand(invitation.Id));

        result.Error.Should().Be(InvitationErrors.NotPending);
    }

    [Fact]
    public async Task Fails_when_the_invitation_belongs_to_another_tenant()
    {
        var other = await postgres.CreateTenantAsync();
        var (invitation, _) = await Invitations.InviteAsync(other);
        var owner = await postgres.CreateTenantAsync();

        var result = await Invitations.SendAsAsync(owner, new RevokeInvitationCommand(invitation.Id));

        result.Error.Should().Be(InvitationErrors.NotFound);
        (await _records.InvitationAsync(invitation.Id)).Single().RevokedAt.Should().BeNull();
    }

    [Fact]
    public async Task Fails_when_the_caller_is_a_member()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);
        var (invitation, _) = await Invitations.InviteAsync(owner);

        var result = await Invitations.SendAsAsync(member, new RevokeInvitationCommand(invitation.Id));

        result.Error.Should().Be(InvitationErrors.ManageForbidden);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(new RevokeInvitationCommand(Guid.CreateVersion7()));

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
