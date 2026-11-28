using AwesomeAssertions;
using Backend.Application.Common.Abstractions;
using Backend.Application.Profile.GetProfile;
using Backend.Application.Tests.Accounts;
using Backend.Domain.Accounts;
using Backend.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Application.Tests.Profile.GetProfile;

public sealed class GetProfileHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const int RecoveryCodeCount = 10;

    private readonly ApplicationHost _host = new(postgres);

    private AccountScenarios Accounts => new(_host);

    [Fact]
    public async Task Returns_the_preferences_of_a_new_account_without_two_factor_authentication()
    {
        var account = await Accounts.SignUpConfirmedAsync(Language.De);

        var (result, _) = await _host.SendInRequestAsync(new GetProfileQuery(), await Accounts.SignedInAsync(account));

        result.Value.Should().Be(new ProfileDto(account.Email, Language.De, Theme.System, TwoFactorEnabled: false, RecoveryCodesLeft: 0));
    }

    [Fact]
    public async Task Counts_the_recovery_codes_not_used_yet()
    {
        var (account, secrets) = await Accounts.SignUpWithTwoFactorAsync();
        await _host.RunAsync(services =>
            services.GetRequiredService<IUserAccounts>().CheckRecoveryCodeAsync(account.Id, secrets.RecoveryCodes[0]));

        var (result, _) = await _host.SendInRequestAsync(new GetProfileQuery(), await Accounts.SignedInAsync(account));

        result.Value.Should().Be(
            new ProfileDto(account.Email, Language.En, Theme.System, TwoFactorEnabled: true, RecoveryCodeCount - 1));
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(new GetProfileQuery());

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();
}
