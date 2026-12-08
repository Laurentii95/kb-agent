using AwesomeAssertions;
using Backend.Application.Accounts;
using Backend.Application.Common.Abstractions;
using Backend.Application.Invitations.AcceptInvitation;
using Backend.Application.Invitations.RevokeInvitation;
using Backend.Application.Tests.Accounts;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using Backend.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Application.Tests.Invitations.AcceptInvitation;

public sealed class AcceptInvitationHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private InvitationScenarios Invitations => new(_host, _records);

    private AccountScenarios Accounts => new(_host);

    [Fact]
    public async Task Adds_an_existing_account_to_the_tenant_with_the_role_of_the_invitation_without_a_password()
    {
        var owner = await postgres.CreateTenantAsync();
        var account = await Accounts.SignUpConfirmedAsync();
        var (invitation, link) = await Invitations.InviteAsync(owner, account.Email, TenantRole.Admin);

        var result = await _host.SendAsync(Accept(link, password: null));

        result.IsSuccess.Should().BeTrue();
        (await _records.MembershipsOfAsync(account.Id)).Select(membership => (membership.TenantId, membership.Role))
            .Should().Contain((owner.ActiveTenantId, TenantRole.Admin)).And.HaveCount(2);
        (await _records.InvitationAsync(invitation.Id)).Single().AcceptedAt.Should().NotBeNull();
        (await _records.AuditEventsOfAsync(owner.ActiveTenantId)).Should().Equal(
            (AuditAction.InvitationCreated, AuditActorType.User, owner.Id),
            (AuditAction.InvitationAccepted, AuditActorType.User, account.Id),
            (AuditAction.MembershipCreated, AuditActorType.User, account.Id));
    }

    [Fact]
    public async Task Creates_a_confirmed_account_that_belongs_only_to_the_inviting_tenant_when_the_address_has_none()
    {
        var owner = await postgres.CreateTenantAsync();
        var (invitation, link) = await Invitations.InviteAsync(owner);

        var result = await _host.SendAsync(Accept(link, AccountScenarios.Password, Language.Es));

        result.IsSuccess.Should().BeTrue();
        var account = await Accounts.FindAsync(invitation.Email);
        account.Should().BeEquivalentTo(new { Language = Language.Es, EmailConfirmed = true });
        (await _records.MembershipsOfAsync(account.Id)).Select(membership => (membership.TenantId, membership.Role))
            .Should().Equal((owner.ActiveTenantId, TenantRole.Member));
        var check = await _host.RunAsync(services =>
            services.GetRequiredService<IUserAccounts>().CheckPasswordAsync(invitation.Email, AccountScenarios.Password));
        check.Outcome.Should().Be(PasswordCheckOutcome.Succeeded);
    }

    [Fact]
    public async Task Fails_on_the_password_field_without_creating_the_account_when_the_address_has_none_and_no_password_is_given()
    {
        var owner = await postgres.CreateTenantAsync();
        var (invitation, link) = await Invitations.InviteAsync(owner);

        var result = await _host.SendAsync(Accept(link, password: null));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(AcceptInvitationCommand.Password), AccountErrors.PasswordInvalidCode));
        (await FindOrNullAsync(invitation.Email)).Should().BeNull();
        (await _records.InvitationAsync(invitation.Id)).Single().AcceptedAt.Should().BeNull();
    }

    [Fact]
    public async Task Fails_on_the_password_field_when_the_password_breaks_the_policy()
    {
        var owner = await postgres.CreateTenantAsync();
        var (_, link) = await Invitations.InviteAsync(owner);

        var result = await _host.SendAsync(Accept(link, "short"));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(AcceptInvitationCommand.Password), AccountErrors.PasswordInvalidCode));
    }

    [Fact]
    public async Task Fails_when_the_invitation_was_already_accepted()
    {
        var owner = await postgres.CreateTenantAsync();
        var (_, link) = await Invitations.InviteAsync(owner);
        await _host.SendAsync(Accept(link, AccountScenarios.Password));

        var result = await _host.SendAsync(Accept(link, AccountScenarios.Password));

        result.Error.Should().Be(InvitationErrors.LinkInvalid);
    }

    [Fact]
    public async Task Fails_without_joining_when_the_invitation_was_revoked()
    {
        var owner = await postgres.CreateTenantAsync();
        var (invitation, link) = await Invitations.InviteAsync(owner);
        await Invitations.SendAsAsync(owner, new RevokeInvitationCommand(invitation.Id));

        var result = await _host.SendAsync(Accept(link, AccountScenarios.Password));

        result.Error.Should().Be(InvitationErrors.LinkInvalid);
        (await FindOrNullAsync(invitation.Email)).Should().BeNull();
    }

    [Fact]
    public async Task Fails_when_the_invitation_expired()
    {
        var owner = await postgres.CreateTenantAsync();
        var (invitation, link) = await Invitations.InviteAsync(owner);
        await postgres.ExpireInvitationAsync(invitation.Id);

        var result = await _host.SendAsync(Accept(link, AccountScenarios.Password));

        result.Error.Should().Be(InvitationErrors.LinkInvalid);
    }

    [Fact]
    public async Task Fails_when_the_token_is_wrong()
    {
        var owner = await postgres.CreateTenantAsync();
        var (_, link) = await Invitations.InviteAsync(owner);

        var result = await _host.SendAsync(Accept(link with { Token = "wrong" }, AccountScenarios.Password));

        result.Error.Should().Be(InvitationErrors.LinkInvalid);
    }

    [Fact]
    public async Task Fails_without_accepting_when_the_account_joined_the_tenant_meanwhile()
    {
        var owner = await postgres.CreateTenantAsync();
        var account = await Accounts.SignUpConfirmedAsync();
        var (invitation, link) = await Invitations.InviteAsync(owner, account.Email);
        await using (var context = postgres.CreateDbContext(owner))
        {
            context.Memberships.Add(Membership.Create(owner.ActiveTenantId, account.Id, TenantRole.Member, DateTimeOffset.UnixEpoch));
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var result = await _host.SendAsync(Accept(link, password: null));

        result.Error.Should().Be(InvitationErrors.AlreadyMember);
        (await _records.InvitationAsync(invitation.Id)).Single().AcceptedAt.Should().BeNull();
    }

    [Fact]
    public async Task Fails_on_the_language_field_when_the_language_is_unknown()
    {
        var owner = await postgres.CreateTenantAsync();
        var (_, link) = await Invitations.InviteAsync(owner);

        var result = await _host.SendAsync(Accept(link, AccountScenarios.Password, (Language)99));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(AcceptInvitationCommand.Language), AccountErrors.LanguageInvalidCode));
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private static AcceptInvitationCommand Accept(InvitationLink link, string? password, Language language = Language.En) =>
        new(link.TenantId, link.InvitationId, link.Token, password, language);

    private Task<UserAccount?> FindOrNullAsync(string email) =>
        _host.RunAsync(services => services.GetRequiredService<IUserAccounts>().FindByEmailAsync(email));
}
