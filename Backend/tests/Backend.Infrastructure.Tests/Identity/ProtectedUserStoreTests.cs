using AwesomeAssertions;
using Backend.Domain.Accounts;
using Backend.Infrastructure.Identity;
using Backend.Testing;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Infrastructure.Tests.Identity;

public sealed class ProtectedUserStoreTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const string Password = "Correct-horse-42";

    private const string AuthenticatorKeyToken = "AuthenticatorKey";

    private const string RecoveryCodesToken = "RecoveryCodes";

    private const int RecoveryCodeCount = 10;

    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Stores_the_authenticator_key_encrypted_and_reads_it_back_in_clear()
    {
        var (userId, key) = await _host.RunAsync(async services =>
        {
            var users = services.GetRequiredService<UserManager<User>>();
            var user = await CreateUserAsync(users);
            await users.ResetAuthenticatorKeyAsync(user);
            return (user.Id, await users.GetAuthenticatorKeyAsync(user));
        });

        var readBack = await _host.RunAsync(async services =>
        {
            var users = services.GetRequiredService<UserManager<User>>();
            return await users.GetAuthenticatorKeyAsync(await FindAsync(users, userId));
        });

        key.Should().NotBeNullOrEmpty();
        readBack.Should().Be(key);
        (await _records.UserTokensOfAsync(userId)).Should().ContainSingle(token => token.Name == AuthenticatorKeyToken)
            .Which.Value.Should().NotContain(key);
    }

    [Fact]
    public async Task Stores_no_recovery_code_in_clear()
    {
        var (userId, codes) = await _host.RunAsync(async services =>
        {
            var users = services.GetRequiredService<UserManager<User>>();
            var user = await CreateUserAsync(users);
            return (user.Id, (await users.GenerateNewTwoFactorRecoveryCodesAsync(user, RecoveryCodeCount))?.ToList() ?? []);
        });

        var stored = (await _records.UserTokensOfAsync(userId)).Single(token => token.Name == RecoveryCodesToken).Value;

        codes.Should().HaveCount(RecoveryCodeCount);
        codes.Should().AllSatisfy(code => stored.Should().NotContain(code));
    }

    [Fact]
    public async Task Redeems_a_recovery_code_only_once_ignoring_its_case_and_surrounding_spaces()
    {
        var (first, second, left) = await _host.RunAsync(async services =>
        {
            var users = services.GetRequiredService<UserManager<User>>();
            var user = await CreateUserAsync(users);
            var code = (await users.GenerateNewTwoFactorRecoveryCodesAsync(user, RecoveryCodeCount))?.First()
                ?? throw new InvalidOperationException("No recovery code was generated.");
            var firstUse = await users.RedeemTwoFactorRecoveryCodeAsync(user, $" {code.ToLowerInvariant()} ");
            var secondUse = await users.RedeemTwoFactorRecoveryCodeAsync(user, code);
            return (firstUse.Succeeded, secondUse.Succeeded, await users.CountRecoveryCodesAsync(user));
        });

        first.Should().BeTrue();
        second.Should().BeFalse();
        left.Should().Be(RecoveryCodeCount - 1);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private static async Task<User> CreateUserAsync(UserManager<User> users)
    {
        var user = User.Create($"{Guid.CreateVersion7():N}@kb-agent.test", Language.En);
        (await users.CreateAsync(user, Password)).Succeeded.Should().BeTrue();
        return user;
    }

    private static async Task<User> FindAsync(UserManager<User> users, Guid userId) =>
        await users.FindByIdAsync(userId.ToString()) ?? throw new InvalidOperationException($"No user {userId}.");
}
