using Backend.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Testing;

/// <summary>The secrets of an account with two-factor authentication, as its owner received them.</summary>
/// <param name="AuthenticatorKey">The key shared with the authenticator app.</param>
/// <param name="RecoveryCodes">The recovery codes, each usable once.</param>
public sealed record TwoFactorSecrets(string AuthenticatorKey, IReadOnlyList<string> RecoveryCodes)
{
    private const int RecoveryCodeCount = 10;

    /// <summary>The code the authenticator app shows now.</summary>
    public string CurrentCode => TotpCode.Current(AuthenticatorKey);

    /// <summary>Enables two-factor authentication on an account, as the owner would with an authenticator app.</summary>
    /// <param name="services">The services of a request, with the Identity user manager.</param>
    /// <param name="userId">The account.</param>
    /// <returns>The secrets of the account.</returns>
    public static async Task<TwoFactorSecrets> EnableAsync(IServiceProvider services, Guid userId)
    {
        var users = services.GetRequiredService<UserManager<User>>();
        var user = await users.FindByIdAsync(userId.ToString())
            ?? throw new InvalidOperationException($"The account {userId} does not exist.");
        await users.ResetAuthenticatorKeyAsync(user);
        await users.SetTwoFactorEnabledAsync(user, enabled: true);
        var key = await users.GetAuthenticatorKeyAsync(user)
            ?? throw new InvalidOperationException("The authenticator key was not stored.");
        var codes = await users.GenerateNewTwoFactorRecoveryCodesAsync(user, RecoveryCodeCount)
            ?? throw new InvalidOperationException("No recovery code was generated.");
        return new TwoFactorSecrets(key, codes.ToList());
    }
}
