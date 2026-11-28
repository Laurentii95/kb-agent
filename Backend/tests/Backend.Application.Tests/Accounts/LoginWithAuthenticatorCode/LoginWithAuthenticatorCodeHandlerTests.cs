using AwesomeAssertions;
using Backend.Application.Accounts.Login;
using Backend.Application.Accounts.LoginWithAuthenticatorCode;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Testing;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;
using Xunit;

namespace Backend.Application.Tests.Accounts.LoginWithAuthenticatorCode;

public sealed class LoginWithAuthenticatorCodeHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const int MaxFailedAccessAttempts = 5;

    private const string AuthenticationCookie = "__Host-kb-agent=";

    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private AccountScenarios Accounts => new(_host);

    [Fact]
    public async Task Signs_in_with_the_authentication_cookie_when_the_code_is_right()
    {
        var (account, secrets) = await Accounts.SignUpWithTwoFactorAsync();
        var step = await PassPasswordAsync(account.Email);

        var (result, httpContext) = await SendCodeAsync(secrets.CurrentCode, step);

        result.IsSuccess.Should().BeTrue();
        httpContext.Response.Headers[HeaderNames.SetCookie].ToString().Should().Contain(AuthenticationCookie);
    }

    [Fact]
    public async Task Fails_without_signing_in_when_the_code_is_wrong()
    {
        var (account, _) = await Accounts.SignUpWithTwoFactorAsync();
        var step = await PassPasswordAsync(account.Email);

        var (result, httpContext) = await SendCodeAsync(TotpCode.Wrong, step);

        result.Error.Should().Be(AccountErrors.TwoFactorCodeInvalid);
        httpContext.Response.Headers[HeaderNames.SetCookie].ToString().Should().NotContain(AuthenticationCookie);
    }

    [Fact]
    public async Task Fails_when_no_two_factor_step_is_pending()
    {
        var (_, secrets) = await Accounts.SignUpWithTwoFactorAsync();

        var result = await _host.SendAsync(new LoginWithAuthenticatorCodeCommand(secrets.CurrentCode));

        result.Error.Should().Be(AccountErrors.TwoFactorStepExpired);
    }

    [Fact]
    public async Task Locks_the_account_out_and_audits_it_in_its_tenant_after_too_many_wrong_codes()
    {
        var (account, secrets) = await Accounts.SignUpWithTwoFactorAsync();
        var step = await PassPasswordAsync(account.Email);
        await FailAsync(step, MaxFailedAccessAttempts);

        var (result, _) = await SendCodeAsync(secrets.CurrentCode, step);

        result.Error.Should().Be(AccountErrors.TwoFactorCodeInvalid);
        var tenantId = (await _records.MembershipsOfAsync(account.Id)).Single().TenantId;
        (await _records.AuditEventsOfAsync(tenantId)).Should().ContainSingle(auditEvent => auditEvent.Action == AuditAction.AccountLockedOut)
            .Which.Should().Be((AuditAction.AccountLockedOut, AuditActorType.User, (Guid?)account.Id));
    }

    [Fact]
    public async Task Keeps_counting_wrong_codes_when_the_password_is_entered_again()
    {
        var (account, secrets) = await Accounts.SignUpWithTwoFactorAsync();
        await FailAsync(await PassPasswordAsync(account.Email), MaxFailedAccessAttempts - 1);
        var step = await PassPasswordAsync(account.Email);
        await FailAsync(step, attempts: 1);

        var (result, _) = await SendCodeAsync(secrets.CurrentCode, step);

        result.Error.Should().Be(AccountErrors.TwoFactorCodeInvalid);
    }

    [Fact]
    public async Task Fails_with_the_invalid_field_when_the_code_is_empty()
    {
        var result = await _host.SendAsync(new LoginWithAuthenticatorCodeCommand(string.Empty));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(LoginWithAuthenticatorCodeCommand.Code), AccountErrors.TwoFactorCodeInvalid.Code));
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private async Task<HttpContext> PassPasswordAsync(string email)
    {
        var (result, httpContext) = await _host.SendInRequestAsync(
            new LoginCommand(email, AccountScenarios.Password), user: null);
        result.Value.TwoFactorRequired.Should().BeTrue();
        return httpContext;
    }

    private Task<(Result Response, HttpContext HttpContext)> SendCodeAsync(string code, HttpContext step) =>
        _host.SendInRequestAsync(new LoginWithAuthenticatorCodeCommand(code), user: null, cookiesFrom: step);

    private async Task FailAsync(HttpContext step, int attempts)
    {
        for (var attempt = 0; attempt < attempts; attempt++)
        {
            await SendCodeAsync(TotpCode.Wrong, step);
        }
    }
}
