using AwesomeAssertions;
using Backend.Application.Invitations.InspectInvitation;
using Backend.Application.Invitations.RevokeInvitation;
using Backend.Application.Tests.Accounts;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using Backend.Testing;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Application.Tests.Invitations.InspectInvitation;

public sealed class InspectInvitationHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private InvitationScenarios Invitations => new(_host, _records);

    private AccountScenarios Accounts => new(_host);

    [Fact]
    public async Task Returns_the_invitation_with_its_tenant_when_the_address_has_no_account()
    {
        var owner = await postgres.CreateTenantAsync();
        var (invitation, link) = await Invitations.InviteAsync(owner, role: TenantRole.Admin);

        var result = await _host.SendAsync(Inspect(link));

        result.Value.Should().BeEquivalentTo(new
        {
            TenantName = await TenantNameAsync(owner),
            invitation.Email,
            Role = TenantRole.Admin,
            AccountExists = false,
        });
    }

    [Fact]
    public async Task Tells_that_the_address_has_an_account()
    {
        var owner = await postgres.CreateTenantAsync();
        var account = await Accounts.SignUpConfirmedAsync();
        var (_, link) = await Invitations.InviteAsync(owner, account.Email);

        var result = await _host.SendAsync(Inspect(link));

        result.Value.AccountExists.Should().BeTrue();
    }

    [Fact]
    public async Task Fails_when_the_token_is_wrong()
    {
        var owner = await postgres.CreateTenantAsync();
        var (_, link) = await Invitations.InviteAsync(owner);

        var result = await _host.SendAsync(Inspect(link with { Token = link.Token + "x" }));

        result.Error.Should().Be(InvitationErrors.LinkInvalid);
    }

    [Fact]
    public async Task Fails_when_the_tenant_is_not_the_one_of_the_invitation()
    {
        var owner = await postgres.CreateTenantAsync();
        var other = await postgres.CreateTenantAsync();
        var (_, link) = await Invitations.InviteAsync(owner);

        var result = await _host.SendAsync(Inspect(link with { TenantId = other.ActiveTenantId }));

        result.Error.Should().Be(InvitationErrors.LinkInvalid);
    }

    [Fact]
    public async Task Fails_when_the_invitation_was_revoked()
    {
        var owner = await postgres.CreateTenantAsync();
        var (invitation, link) = await Invitations.InviteAsync(owner);
        await Invitations.SendAsAsync(owner, new RevokeInvitationCommand(invitation.Id));

        var result = await _host.SendAsync(Inspect(link));

        result.Error.Should().Be(InvitationErrors.LinkInvalid);
    }

    [Fact]
    public async Task Fails_when_the_invitation_expired()
    {
        var owner = await postgres.CreateTenantAsync();
        var (invitation, link) = await Invitations.InviteAsync(owner);
        await postgres.ExpireInvitationAsync(invitation.Id);

        var result = await _host.SendAsync(Inspect(link));

        result.Error.Should().Be(InvitationErrors.LinkInvalid);
    }

    [Fact]
    public async Task Fails_with_the_invalid_fields_when_the_link_misses_its_values()
    {
        var result = await _host.SendAsync(new InspectInvitationQuery(Guid.Empty, Guid.Empty, string.Empty));

        result.Error.Fields.Select(field => field.Code).Should().AllBe(InvitationErrors.LinkInvalid.Code).And.HaveCount(3);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private static InspectInvitationQuery Inspect(InvitationLink link) => new(link.TenantId, link.InvitationId, link.Token);

    private async Task<string> TenantNameAsync(TestUser owner)
    {
        await using var context = postgres.CreateDbContext(owner);
        return await context.Tenants.Select(tenant => tenant.Name).SingleAsync(TestContext.Current.CancellationToken);
    }
}
