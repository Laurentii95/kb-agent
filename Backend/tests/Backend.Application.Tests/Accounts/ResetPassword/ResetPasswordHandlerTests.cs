using AwesomeAssertions;
using Backend.Application.Accounts.Login;
using Backend.Application.Accounts.RequestPasswordReset;
using Backend.Application.Accounts.ResetPassword;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Accounts.ResetPassword;

public sealed class ResetPasswordHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const string NewPassword = "Brand-new-password-9";

    private const int MaxFailedAccessAttempts = 5;

    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private AccountScenarios Accounts => new(_host);

    [Fact]
    public async Task Replaces_the_password_and_audits_it_when_the_link_is_valid()
    {
        var account = await Accounts.SignUpConfirmedAsync();
        var (userId, token) = await RequestResetLinkAsync(account.Email);

        var result = await _host.SendAsync(new ResetPasswordCommand(userId, token, NewPassword));

        result.IsSuccess.Should().BeTrue();
        (await _host.SendAsync(new LoginCommand(account.Email, NewPassword))).IsSuccess.Should().BeTrue();
        (await _host.SendAsync(new LoginCommand(account.Email, AccountScenarios.Password))).Error
            .Should().Be(AccountErrors.InvalidCredentials);
        var tenantId = (await _records.MembershipsOfAsync(account.Id)).Single().TenantId;
        (await _records.AuditEventsOfAsync(tenantId)).Should()
            .Contain((AuditAction.PasswordReset, AuditActorType.User, (Guid?)account.Id));
    }

    [Fact]
    public async Task Lifts_the_lockout_when_the_password_is_reset()
    {
        var account = await Accounts.SignUpConfirmedAsync();
        for (var attempt = 0; attempt < MaxFailedAccessAttempts; attempt++)
        {
            await _host.SendAsync(new LoginCommand(account.Email, "Wrong-password-1"));
        }

        var (userId, token) = await RequestResetLinkAsync(account.Email);
        await _host.SendAsync(new ResetPasswordCommand(userId, token, NewPassword));

        (await _host.SendAsync(new LoginCommand(account.Email, NewPassword))).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Fails_without_changing_the_password_when_the_token_is_not_valid()
    {
        var account = await Accounts.SignUpConfirmedAsync();

        var result = await _host.SendAsync(new ResetPasswordCommand(account.Id, "not-a-valid-token", NewPassword));

        result.Error.Should().Be(AccountErrors.ResetLinkInvalid);
        (await _host.SendAsync(new LoginCommand(account.Email, AccountScenarios.Password))).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Fails_with_the_invalid_fields_when_the_link_is_empty_and_the_password_is_weak()
    {
        var result = await _host.SendAsync(new ResetPasswordCommand(Guid.Empty, string.Empty, "weak"));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(ResetPasswordCommand.UserId), AccountErrors.ResetLinkInvalid.Code),
            new FieldError(nameof(ResetPasswordCommand.Token), AccountErrors.ResetLinkInvalid.Code),
            new FieldError(nameof(ResetPasswordCommand.NewPassword), AccountErrors.PasswordInvalidCode));
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private async Task<(Guid UserId, string Token)> RequestResetLinkAsync(string email)
    {
        await _host.SendAsync(new RequestPasswordResetCommand(email, ClientApp.Admin));
        return AccountScenarios.ReadLink((await _records.QueuedEmailsToAsync(email)).Last().Link);
    }
}
