using AwesomeAssertions;
using Backend.Application.Profile.DisableTwoFactor;
using Backend.Application.Tests.Accounts;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Testing;
using Backend.Domain.Common;
using Xunit;

namespace Backend.Application.Tests.Profile.DisableTwoFactor;

public sealed class DisableTwoFactorHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const int MaxFailedAccessAttempts = 5;

    private const string WrongPassword = "Wrong-horse-42";

    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private AccountScenarios Accounts => new(_host);

    [Fact]
    public async Task Disables_two_factor_authentication_and_audits_it_when_the_password_is_right()
    {
        var (account, _) = await Accounts.SignUpWithTwoFactorAsync();

        var (result, _) = await _host.SendInRequestAsync(
            new DisableTwoFactorCommand(AccountScenarios.Password), await Accounts.SignedInAsync(account));

        result.IsSuccess.Should().BeTrue();
        (await Accounts.FindAsync(account.Email)).TwoFactorEnabled.Should().BeFalse();
        var tenantId = (await _records.MembershipsOfAsync(account.Id)).Single().TenantId;
        (await _records.AuditEventsOfAsync(tenantId)).Should().Contain((AuditAction.TwoFactorDisabled, AuditActorType.User, (Guid?)account.Id));
    }

    [Fact]
    public async Task Fails_and_stays_enabled_when_the_password_is_wrong()
    {
        var (account, _) = await Accounts.SignUpWithTwoFactorAsync();

        var (result, _) = await _host.SendInRequestAsync(
            new DisableTwoFactorCommand(WrongPassword), await Accounts.SignedInAsync(account));

        result.Error.Should().Be(AccountErrors.PasswordIncorrect);
        (await Accounts.FindAsync(account.Email)).TwoFactorEnabled.Should().BeTrue();
    }

    [Fact]
    public async Task Locks_the_account_out_and_audits_it_after_too_many_wrong_passwords()
    {
        var (account, _) = await Accounts.SignUpWithTwoFactorAsync();
        var user = await Accounts.SignedInAsync(account);
        for (var attempt = 0; attempt < MaxFailedAccessAttempts; attempt++)
        {
            await _host.SendInRequestAsync(new DisableTwoFactorCommand(WrongPassword), user);
        }

        var (result, _) = await _host.SendInRequestAsync(new DisableTwoFactorCommand(AccountScenarios.Password), user);

        result.Error.Should().Be(AccountErrors.PasswordIncorrect);
        var tenantId = (await _records.MembershipsOfAsync(account.Id)).Single().TenantId;
        (await _records.AuditEventsOfAsync(tenantId)).Should().ContainSingle(auditEvent => auditEvent.Action == AuditAction.AccountLockedOut);
    }

    [Fact]
    public async Task Fails_when_two_factor_authentication_is_not_enabled()
    {
        var account = await Accounts.SignUpConfirmedAsync();

        var (result, _) = await _host.SendInRequestAsync(
            new DisableTwoFactorCommand(AccountScenarios.Password), await Accounts.SignedInAsync(account));

        result.Error.Should().Be(AccountErrors.TwoFactorNotEnabled);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(new DisableTwoFactorCommand(AccountScenarios.Password));

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    [Fact]
    public async Task Fails_with_the_invalid_field_when_the_password_is_empty()
    {
        var result = await _host.SendAsync(new DisableTwoFactorCommand(string.Empty));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(DisableTwoFactorCommand.Password), AccountErrors.PasswordIncorrect.Code));
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
