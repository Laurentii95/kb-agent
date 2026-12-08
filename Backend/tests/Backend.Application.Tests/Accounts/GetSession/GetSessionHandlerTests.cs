using AwesomeAssertions;
using Backend.Application.Accounts;
using Backend.Application.Accounts.GetSession;
using Backend.Domain.Accounts;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Accounts.GetSession;

public sealed class GetSessionHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private AccountScenarios Accounts => new(_host);

    [Fact]
    public async Task Returns_no_session_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(new GetSessionQuery());

        result.Value.Should().BeNull();
    }

    [Fact]
    public async Task Returns_the_user_and_the_active_tenant_when_the_caller_is_signed_in()
    {
        var account = await Accounts.SignUpConfirmedAsync(Language.Es);
        var tenantId = (await _records.MembershipsOfAsync(account.Id)).Single().TenantId;

        var (result, _) = await _host.SendInRequestAsync(
            new GetSessionQuery(), AccountScenarios.SignedIn(account.Id, tenantId, TenantRole.Owner));

        result.Value.Should().Be(new SessionDto(
            account.Id, account.Email, Language.Es, Theme.System, new ActiveTenantDto(tenantId, "Workspace", TenantRole.Owner)));
    }

    [Fact]
    public async Task Returns_the_user_without_a_tenant_when_the_session_has_no_active_tenant()
    {
        var account = await Accounts.CreateWithoutTenantAsync();

        var (result, _) = await _host.SendInRequestAsync(
            new GetSessionQuery(), AccountScenarios.SignedInWithoutTenant(account.Id));

        result.Value.Should().Be(new SessionDto(account.Id, account.Email, Language.En, Theme.System, Tenant: null));
    }

    [Fact]
    public async Task Fails_when_the_user_has_no_membership_in_the_active_tenant()
    {
        var account = await Accounts.SignUpConfirmedAsync();
        var otherTenant = await postgres.CreateTenantAsync();

        var (result, _) = await _host.SendInRequestAsync(
            new GetSessionQuery(), AccountScenarios.SignedIn(account.Id, otherTenant.ActiveTenantId, TenantRole.Owner));

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    [Fact]
    public async Task Fails_when_the_account_no_longer_exists()
    {
        var owner = await postgres.CreateTenantAsync();

        var (result, _) = await _host.SendInRequestAsync(
            new GetSessionQuery(), AccountScenarios.SignedIn(owner.Id, owner.ActiveTenantId, TenantRole.Owner));

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
