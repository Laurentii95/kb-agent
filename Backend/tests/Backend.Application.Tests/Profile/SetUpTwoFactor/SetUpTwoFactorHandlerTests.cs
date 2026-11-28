using AwesomeAssertions;
using Backend.Application.Profile.SetUpTwoFactor;
using Backend.Application.Tests.Accounts;
using Backend.Domain.Accounts;
using Backend.Testing;
using Microsoft.Net.Http.Headers;
using Xunit;

namespace Backend.Application.Tests.Profile.SetUpTwoFactor;

public sealed class SetUpTwoFactorHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const string AuthenticationCookie = "__Host-kb-agent=";

    private readonly ApplicationHost _host = new(postgres);

    private AccountScenarios Accounts => new(_host);

    [Fact]
    public async Task Returns_a_key_with_the_uri_of_the_issuer_and_the_account()
    {
        var account = await Accounts.SignUpConfirmedAsync();

        var (result, _) = await _host.SendInRequestAsync(new SetUpTwoFactorCommand(), await Accounts.SignedInAsync(account));

        var setup = result.Value;
        setup.AuthenticatorUri.Should().Be(
            $"otpauth://totp/{ApplicationHost.TwoFactorIssuer}:{Uri.EscapeDataString(account.Email)}"
            + $"?secret={setup.Key}&issuer={ApplicationHost.TwoFactorIssuer}&digits=6");
    }

    [Fact]
    public async Task Gives_a_new_key_every_time_and_keeps_the_session()
    {
        var account = await Accounts.SignUpConfirmedAsync();
        var user = await Accounts.SignedInAsync(account);
        var (first, _) = await _host.SendInRequestAsync(new SetUpTwoFactorCommand(), user);

        var (second, httpContext) = await _host.SendInRequestAsync(new SetUpTwoFactorCommand(), user);

        second.Value.Key.Should().NotBe(first.Value.Key);
        httpContext.Response.Headers[HeaderNames.SetCookie].ToString().Should().Contain(AuthenticationCookie);
    }

    [Fact]
    public async Task Fails_when_two_factor_authentication_is_already_enabled()
    {
        var (account, _) = await Accounts.SignUpWithTwoFactorAsync();

        var (result, _) = await _host.SendInRequestAsync(new SetUpTwoFactorCommand(), await Accounts.SignedInAsync(account));

        result.Error.Should().Be(AccountErrors.TwoFactorAlreadyEnabled);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(new SetUpTwoFactorCommand());

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
