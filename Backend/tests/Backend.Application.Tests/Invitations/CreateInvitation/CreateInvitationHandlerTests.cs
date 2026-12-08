using System.Globalization;
using AwesomeAssertions;
using Backend.Application.Invitations;
using Backend.Application.Invitations.CreateInvitation;
using Backend.Application.Tests.Accounts;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Invitations.CreateInvitation;

public sealed class CreateInvitationHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private InvitationScenarios Invitations => new(_host, _records);

    private AccountScenarios Accounts => new(_host);

    [Fact]
    public async Task Creates_a_pending_invitation_valid_for_the_expiry_and_records_it()
    {
        var owner = await postgres.CreateTenantAsync();
        var email = AccountScenarios.UniqueEmail();

        var result = await Invitations.SendAsAsync(owner, new CreateInvitationCommand(email, TenantRole.Admin));

        result.IsSuccess.Should().BeTrue();
        var invitation = result.Value;
        invitation.Should().BeEquivalentTo(new { Email = email, Role = TenantRole.Admin, Status = InvitationStatus.Pending });
        invitation.ExpiresAt.Should().Be(invitation.CreatedAt.AddDays(InvitationOptions.DefaultExpiryDays));
        (await _records.AuditEventsOfAsync(owner.ActiveTenantId)).Should().Equal(
            (AuditAction.InvitationCreated, AuditActorType.User, owner.Id));
    }

    [Fact]
    public async Task Stores_only_the_hash_of_the_token_of_the_link()
    {
        var owner = await postgres.CreateTenantAsync();

        var (invitation, link) = await Invitations.InviteAsync(owner);

        var stored = (await _records.InvitationAsync(invitation.Id)).Single();
        stored.TokenHash.Should().HaveLength(TenantInvitation.TokenHashLength).And.NotContain(link.Token);
        link.Should().Be(new InvitationLink(owner.ActiveTenantId, invitation.Id, link.Token));
    }

    [Fact]
    public async Task Queues_the_link_in_the_language_of_the_request_when_the_address_has_no_account()
    {
        var owner = await postgres.CreateTenantAsync();
        var email = AccountScenarios.UniqueEmail();
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("it-IT");

        await Invitations.SendAsAsync(owner, new CreateInvitationCommand(email, TenantRole.Member));

        var emails = await _records.QueuedEmailsToAsync(email);
        emails.Should().ContainSingle().Which.Subject.Should().StartWith("Sei stato invitato in Tenant ");
        emails[0].Link.AbsoluteUri.Should().StartWith($"{ApplicationHost.AdminBaseUrl}accept-invitation#tenantId={owner.ActiveTenantId}&invitationId=");
    }

    [Fact]
    public async Task Queues_the_link_in_the_language_of_the_account_when_the_address_has_one()
    {
        var owner = await postgres.CreateTenantAsync();
        var account = await Accounts.SignUpConfirmedAsync(Language.De);
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("it");

        await Invitations.SendAsAsync(owner, new CreateInvitationCommand(account.Email, TenantRole.Member));

        (await _records.QueuedEmailsToAsync(account.Email))[^1].Subject.Should().StartWith("Einladung zu Tenant ");
    }

    [Fact]
    public async Task Stores_the_address_in_lower_case()
    {
        var owner = await postgres.CreateTenantAsync();
        var email = AccountScenarios.UniqueEmail();

        var result = await Invitations.SendAsAsync(
            owner, new CreateInvitationCommand(email.ToUpperInvariant(), TenantRole.Member));

        result.Value.Email.Should().Be(email);
    }

    [Fact]
    public async Task Lets_an_administrator_invite()
    {
        var owner = await postgres.CreateTenantAsync();
        var admin = await postgres.CreateMemberAsync(owner, TenantRole.Admin);

        var result = await Invitations.SendAsAsync(
            admin, new CreateInvitationCommand(AccountScenarios.UniqueEmail(), TenantRole.Member));

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Invites_again_when_the_previous_invitation_expired()
    {
        var owner = await postgres.CreateTenantAsync();
        var (expired, _) = await Invitations.InviteAsync(owner);
        await postgres.ExpireInvitationAsync(expired.Id);

        var result = await Invitations.SendAsAsync(owner, new CreateInvitationCommand(expired.Email, TenantRole.Member));

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Fails_when_the_address_has_a_pending_invitation()
    {
        var owner = await postgres.CreateTenantAsync();
        var (pending, _) = await Invitations.InviteAsync(owner);

        var result = await Invitations.SendAsAsync(owner, new CreateInvitationCommand(pending.Email, TenantRole.Admin));

        result.Error.Should().Be(InvitationErrors.AlreadyInvited);
    }

    [Fact]
    public async Task Fails_when_the_address_belongs_to_a_member_of_the_tenant()
    {
        var account = await Accounts.SignUpConfirmedAsync();
        var caller = await Accounts.SignedInAsync(account);

        var (result, _) = await _host.SendInRequestAsync(
            new CreateInvitationCommand(account.Email, TenantRole.Member), caller);

        result.Error.Should().Be(InvitationErrors.AlreadyMember);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_a_member()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);

        var result = await Invitations.SendAsAsync(
            member, new CreateInvitationCommand(AccountScenarios.UniqueEmail(), TenantRole.Member));

        result.Error.Should().Be(InvitationErrors.ManageForbidden);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(
            new CreateInvitationCommand(AccountScenarios.UniqueEmail(), TenantRole.Member));

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    [Theory]
    [InlineData("not-an-email", TenantRole.Member, nameof(CreateInvitationCommand.Email), AccountErrors.EmailInvalidCode)]
    [InlineData(null, TenantRole.Owner, nameof(CreateInvitationCommand.Role), InvitationErrors.RoleInvalidCode)]
    [InlineData(null, (TenantRole)99, nameof(CreateInvitationCommand.Role), InvitationErrors.RoleInvalidCode)]
    public async Task Fails_with_the_invalid_field_without_inviting_when_the_request_is_invalid(
        string? email, TenantRole role, string field, string code)
    {
        var owner = await postgres.CreateTenantAsync();
        var address = email ?? AccountScenarios.UniqueEmail();

        var result = await Invitations.SendAsAsync(owner, new CreateInvitationCommand(address, role));

        result.Error.Fields.Should().Equal(new FieldError(field, code));
        (await _records.QueuedEmailsToAsync(address)).Should().BeEmpty();
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
