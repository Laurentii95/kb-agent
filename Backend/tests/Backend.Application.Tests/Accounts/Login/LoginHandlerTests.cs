using AwesomeAssertions;
using Backend.Application.Accounts.Login;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Testing;
using Microsoft.Net.Http.Headers;
using Xunit;

namespace Backend.Application.Tests.Accounts.Login;

public sealed class LoginHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const string WrongPassword = "Wrong-password-1";

    private const int MaxFailedAccessAttempts = 5;

    private const string AuthenticationCookie = "__Host-kb-agent=";

    private const string TwoFactorCookie = "__Host-kb-agent-two-factor=";

    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private AccountScenarios Accounts => new(_host);

    [Fact]
    public async Task Signs_in_with_the_authentication_cookie_when_the_credentials_are_valid()
    {
        var account = await Accounts.SignUpConfirmedAsync();

        var (result, httpContext) = await _host.SendInRequestAsync(
            new LoginCommand(account.Email, AccountScenarios.Password), user: null);

        result.Value.Should().Be(new LoginDto(TwoFactorRequired: false));
        httpContext.Response.Headers[HeaderNames.SetCookie].ToString().Should().Contain(AuthenticationCookie);
    }

    [Fact]
    public async Task Signs_in_without_an_active_tenant_when_the_user_belongs_to_no_tenant()
    {
        var account = await Accounts.CreateWithoutTenantAsync();

        var (result, httpContext) = await _host.SendInRequestAsync(
            new LoginCommand(account.Email, AccountScenarios.Password), user: null);

        result.Value.Should().Be(new LoginDto(TwoFactorRequired: false));
        httpContext.Response.Headers[HeaderNames.SetCookie].ToString().Should().Contain(AuthenticationCookie);
    }

    [Fact]
    public async Task Starts_the_two_factor_step_without_signing_in_when_two_factor_is_enabled()
    {
        var (account, _) = await Accounts.SignUpWithTwoFactorAsync();

        var (result, httpContext) = await _host.SendInRequestAsync(
            new LoginCommand(account.Email, AccountScenarios.Password), user: null);

        result.Value.Should().Be(new LoginDto(TwoFactorRequired: true));
        var cookies = httpContext.Response.Headers[HeaderNames.SetCookie].ToString();
        cookies.Should().Contain(TwoFactorCookie);
        cookies.Should().NotContain(AuthenticationCookie);
    }

    [Fact]
    public async Task Fails_without_signing_in_when_the_password_is_wrong()
    {
        var account = await Accounts.SignUpConfirmedAsync();

        var (result, httpContext) = await _host.SendInRequestAsync(new LoginCommand(account.Email, WrongPassword), user: null);

        result.Error.Should().Be(AccountErrors.InvalidCredentials);
        httpContext.Response.Headers[HeaderNames.SetCookie].ToString().Should().NotContain(AuthenticationCookie);
    }

    [Fact]
    public async Task Fails_with_the_same_error_when_no_account_uses_the_email()
    {
        var result = await _host.SendAsync(new LoginCommand(AccountScenarios.UniqueEmail(), AccountScenarios.Password));

        result.Error.Should().Be(AccountErrors.InvalidCredentials);
    }

    [Fact]
    public async Task Tells_the_email_is_not_confirmed_only_when_the_password_is_right()
    {
        var account = await Accounts.SignUpAsync();

        var right = await _host.SendAsync(new LoginCommand(account.Email, AccountScenarios.Password));
        var wrong = await _host.SendAsync(new LoginCommand(account.Email, WrongPassword));

        right.Error.Should().Be(AccountErrors.EmailNotConfirmed);
        wrong.Error.Should().Be(AccountErrors.InvalidCredentials);
    }

    [Fact]
    public async Task Locks_the_account_out_and_audits_it_in_its_tenant_after_too_many_failed_attempts()
    {
        var account = await Accounts.SignUpConfirmedAsync();
        await FailAsync(account.Email, MaxFailedAccessAttempts);

        var result = await _host.SendAsync(new LoginCommand(account.Email, AccountScenarios.Password));

        result.Error.Should().Be(AccountErrors.InvalidCredentials);
        var tenantId = (await _records.MembershipsOfAsync(account.Id)).Single().TenantId;
        (await _records.AuditEventsOfAsync(tenantId)).Should().ContainSingle(auditEvent => auditEvent.Action == AuditAction.AccountLockedOut)
            .Which.Should().Be((AuditAction.AccountLockedOut, AuditActorType.User, (Guid?)account.Id));
    }

    [Fact]
    public async Task Counts_the_failed_attempts_again_from_zero_after_a_successful_sign_in()
    {
        var account = await Accounts.SignUpConfirmedAsync();
        await FailAsync(account.Email, MaxFailedAccessAttempts - 1);
        await _host.SendAsync(new LoginCommand(account.Email, AccountScenarios.Password));
        await FailAsync(account.Email, MaxFailedAccessAttempts - 1);

        var result = await _host.SendAsync(new LoginCommand(account.Email, AccountScenarios.Password));

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Fails_with_the_invalid_fields_when_the_credentials_are_empty()
    {
        var result = await _host.SendAsync(new LoginCommand(string.Empty, string.Empty));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(LoginCommand.Email), AccountErrors.InvalidCredentials.Code),
            new FieldError(nameof(LoginCommand.Password), AccountErrors.InvalidCredentials.Code));
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private async Task FailAsync(string email, int attempts)
    {
        for (var attempt = 0; attempt < attempts; attempt++)
        {
            await _host.SendAsync(new LoginCommand(email, WrongPassword));
        }
    }
}
