using AwesomeAssertions;
using Backend.Application.Profile.EnableTwoFactor;
using Backend.Application.Profile.SetUpTwoFactor;
using Backend.Application.Tests.Accounts;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Profile.EnableTwoFactor;

public sealed class EnableTwoFactorHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const int RecoveryCodeCount = 10;

    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private AccountScenarios Accounts => new(_host);

    [Fact]
    public async Task Enables_two_factor_authentication_with_a_code_of_the_new_key_and_returns_the_recovery_codes()
    {
        var account = await Accounts.SignUpConfirmedAsync();
        var user = await Accounts.SignedInAsync(account);
        var (setup, _) = await _host.SendInRequestAsync(new SetUpTwoFactorCommand(), user);

        var (result, _) = await _host.SendInRequestAsync(new EnableTwoFactorCommand(TotpCode.Current(setup.Value.Key)), user);

        result.Value.Should().HaveCount(RecoveryCodeCount).And.OnlyHaveUniqueItems();
        (await Accounts.FindAsync(account.Email)).TwoFactorEnabled.Should().BeTrue();
    }

    [Fact]
    public async Task Records_the_change_in_the_audit_trail_of_the_tenant()
    {
        var account = await Accounts.SignUpConfirmedAsync();
        var user = await Accounts.SignedInAsync(account);
        var (setup, _) = await _host.SendInRequestAsync(new SetUpTwoFactorCommand(), user);

        await _host.SendInRequestAsync(new EnableTwoFactorCommand(TotpCode.Current(setup.Value.Key)), user);

        var tenantId = (await _records.MembershipsOfAsync(account.Id)).Single().TenantId;
        (await _records.AuditEventsOfAsync(tenantId)).Should().Contain((AuditAction.TwoFactorEnabled, AuditActorType.User, (Guid?)account.Id));
    }

    [Fact]
    public async Task Fails_and_stays_disabled_when_the_code_is_wrong()
    {
        var account = await Accounts.SignUpConfirmedAsync();
        var user = await Accounts.SignedInAsync(account);
        await _host.SendInRequestAsync(new SetUpTwoFactorCommand(), user);

        var (result, _) = await _host.SendInRequestAsync(new EnableTwoFactorCommand(TotpCode.Wrong), user);

        result.Error.Should().Be(AccountErrors.TwoFactorCodeInvalid);
        (await Accounts.FindAsync(account.Email)).TwoFactorEnabled.Should().BeFalse();
    }

    [Fact]
    public async Task Fails_when_two_factor_authentication_is_already_enabled()
    {
        var (account, secrets) = await Accounts.SignUpWithTwoFactorAsync();

        var (result, _) = await _host.SendInRequestAsync(
            new EnableTwoFactorCommand(secrets.CurrentCode), await Accounts.SignedInAsync(account));

        result.Error.Should().Be(AccountErrors.TwoFactorAlreadyEnabled);
    }

    [Fact]
    public async Task Fails_with_the_invalid_field_when_the_code_is_empty()
    {
        var result = await _host.SendAsync(new EnableTwoFactorCommand(string.Empty));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(EnableTwoFactorCommand.Code), AccountErrors.TwoFactorCodeInvalid.Code));
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(new EnableTwoFactorCommand("123456"));

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
