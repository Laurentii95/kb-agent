using AwesomeAssertions;
using Backend.Application.Accounts;
using Backend.Application.Common.Abstractions;
using Backend.Application.Profile.RenewRecoveryCodes;
using Backend.Application.Tests.Accounts;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Testing;
using Microsoft.Extensions.DependencyInjection;
using Backend.Domain.Common;
using Xunit;

namespace Backend.Application.Tests.Profile.RenewRecoveryCodes;

public sealed class RenewRecoveryCodesHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const string WrongPassword = "Wrong-horse-42";

    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private AccountScenarios Accounts => new(_host);

    [Fact]
    public async Task Replaces_the_recovery_codes_so_only_the_new_ones_work()
    {
        var (account, secrets) = await Accounts.SignUpWithTwoFactorAsync();

        var (result, _) = await _host.SendInRequestAsync(
            new RenewRecoveryCodesCommand(AccountScenarios.Password), await Accounts.SignedInAsync(account));

        (await RedeemAsync(account.Id, secrets.RecoveryCodes[0])).Should().Be(SecondFactorCheckOutcome.Invalid);
        (await RedeemAsync(account.Id, result.Value[0])).Should().Be(SecondFactorCheckOutcome.Succeeded);
    }

    [Fact]
    public async Task Records_the_renewal_in_the_audit_trail_of_the_tenant()
    {
        var (account, _) = await Accounts.SignUpWithTwoFactorAsync();

        await _host.SendInRequestAsync(
            new RenewRecoveryCodesCommand(AccountScenarios.Password), await Accounts.SignedInAsync(account));

        var tenantId = (await _records.MembershipsOfAsync(account.Id)).Single().TenantId;
        (await _records.AuditEventsOfAsync(tenantId)).Should().Contain((AuditAction.RecoveryCodesRenewed, AuditActorType.User, (Guid?)account.Id));
    }

    [Fact]
    public async Task Fails_and_keeps_the_codes_when_the_password_is_wrong()
    {
        var (account, secrets) = await Accounts.SignUpWithTwoFactorAsync();

        var (result, _) = await _host.SendInRequestAsync(
            new RenewRecoveryCodesCommand(WrongPassword), await Accounts.SignedInAsync(account));

        result.Error.Should().Be(AccountErrors.PasswordIncorrect);
        (await RedeemAsync(account.Id, secrets.RecoveryCodes[0])).Should().Be(SecondFactorCheckOutcome.Succeeded);
    }

    [Fact]
    public async Task Fails_when_two_factor_authentication_is_not_enabled()
    {
        var account = await Accounts.SignUpConfirmedAsync();

        var (result, _) = await _host.SendInRequestAsync(
            new RenewRecoveryCodesCommand(AccountScenarios.Password), await Accounts.SignedInAsync(account));

        result.Error.Should().Be(AccountErrors.TwoFactorNotEnabled);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(new RenewRecoveryCodesCommand(AccountScenarios.Password));

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    [Fact]
    public async Task Fails_with_the_invalid_field_when_the_password_is_empty()
    {
        var result = await _host.SendAsync(new RenewRecoveryCodesCommand(string.Empty));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(RenewRecoveryCodesCommand.Password), AccountErrors.PasswordIncorrect.Code));
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private async Task<SecondFactorCheckOutcome> RedeemAsync(Guid userId, string recoveryCode) =>
        (await _host.RunAsync(services =>
            services.GetRequiredService<IUserAccounts>().CheckRecoveryCodeAsync(userId, recoveryCode))).Outcome;
}
