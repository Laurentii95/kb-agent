using AwesomeAssertions;
using Backend.Application.Profile.UpdateProfile;
using Backend.Application.Tests.Accounts;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using Backend.Testing;
using Microsoft.Net.Http.Headers;
using Xunit;

namespace Backend.Application.Tests.Profile.UpdateProfile;

public sealed class UpdateProfileHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const string AuthenticationCookie = "__Host-kb-agent=";

    private const Theme UnknownTheme = (Theme)99;

    private readonly ApplicationHost _host = new(postgres);

    private AccountScenarios Accounts => new(_host);

    [Fact]
    public async Task Saves_the_language_and_the_theme()
    {
        var account = await Accounts.SignUpConfirmedAsync();

        var (result, _) = await _host.SendInRequestAsync(
            new UpdateProfileCommand(Language.It, Theme.Dark), await Accounts.SignedInAsync(account));

        result.IsSuccess.Should().BeTrue();
        (await Accounts.FindAsync(account.Email)).Should().Be(account with { Language = Language.It, Theme = Theme.Dark });
    }

    [Fact]
    public async Task Issues_the_session_cookie_again_so_it_carries_the_new_language()
    {
        var account = await Accounts.SignUpConfirmedAsync();

        var (_, httpContext) = await _host.SendInRequestAsync(
            new UpdateProfileCommand(Language.Es, Theme.Light), await Accounts.SignedInAsync(account));

        httpContext.Response.Headers[HeaderNames.SetCookie].ToString().Should().Contain(AuthenticationCookie);
    }

    [Fact]
    public async Task Fails_with_the_invalid_field_when_the_theme_is_unknown()
    {
        var result = await _host.SendAsync(new UpdateProfileCommand(Language.En, UnknownTheme));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(UpdateProfileCommand.Theme), AccountErrors.ThemeInvalidCode));
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(new UpdateProfileCommand(Language.En, Theme.Dark));

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
