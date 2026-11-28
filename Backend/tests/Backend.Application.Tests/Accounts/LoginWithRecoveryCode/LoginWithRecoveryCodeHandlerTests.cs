using AwesomeAssertions;
using Backend.Application.Accounts.Login;
using Backend.Application.Accounts.LoginWithRecoveryCode;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using Backend.Testing;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;
using Xunit;

namespace Backend.Application.Tests.Accounts.LoginWithRecoveryCode;

public sealed class LoginWithRecoveryCodeHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const string AuthenticationCookie = "__Host-kb-agent=";

    private const string WrongRecoveryCode = "AAAAA-AAAAA";

    private readonly ApplicationHost _host = new(postgres);

    private AccountScenarios Accounts => new(_host);

    [Fact]
    public async Task Signs_in_with_the_authentication_cookie_when_the_recovery_code_is_right()
    {
        var (account, secrets) = await Accounts.SignUpWithTwoFactorAsync();

        var (result, httpContext) = await SendCodeAsync(secrets.RecoveryCodes[0], await PassPasswordAsync(account.Email));

        result.IsSuccess.Should().BeTrue();
        httpContext.Response.Headers[HeaderNames.SetCookie].ToString().Should().Contain(AuthenticationCookie);
    }

    [Fact]
    public async Task Fails_when_the_recovery_code_was_already_used()
    {
        var (account, secrets) = await Accounts.SignUpWithTwoFactorAsync();
        await SendCodeAsync(secrets.RecoveryCodes[0], await PassPasswordAsync(account.Email));

        var (result, _) = await SendCodeAsync(secrets.RecoveryCodes[0], await PassPasswordAsync(account.Email));

        result.Error.Should().Be(AccountErrors.RecoveryCodeInvalid);
    }

    [Fact]
    public async Task Fails_without_signing_in_when_the_recovery_code_is_wrong()
    {
        var (account, _) = await Accounts.SignUpWithTwoFactorAsync();

        var (result, httpContext) = await SendCodeAsync(WrongRecoveryCode, await PassPasswordAsync(account.Email));

        result.Error.Should().Be(AccountErrors.RecoveryCodeInvalid);
        httpContext.Response.Headers[HeaderNames.SetCookie].ToString().Should().NotContain(AuthenticationCookie);
    }

    [Fact]
    public async Task Fails_when_no_two_factor_step_is_pending()
    {
        var (_, secrets) = await Accounts.SignUpWithTwoFactorAsync();

        var result = await _host.SendAsync(new LoginWithRecoveryCodeCommand(secrets.RecoveryCodes[0]));

        result.Error.Should().Be(AccountErrors.TwoFactorStepExpired);
    }

    [Fact]
    public async Task Fails_with_the_invalid_field_when_the_recovery_code_is_empty()
    {
        var result = await _host.SendAsync(new LoginWithRecoveryCodeCommand(string.Empty));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(LoginWithRecoveryCodeCommand.RecoveryCode), AccountErrors.RecoveryCodeInvalid.Code));
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private async Task<HttpContext> PassPasswordAsync(string email) =>
        (await _host.SendInRequestAsync(new LoginCommand(email, AccountScenarios.Password), user: null)).HttpContext;

    private Task<(Result Response, HttpContext HttpContext)> SendCodeAsync(string recoveryCode, HttpContext step) =>
        _host.SendInRequestAsync(new LoginWithRecoveryCodeCommand(recoveryCode), user: null, cookiesFrom: step);
}
