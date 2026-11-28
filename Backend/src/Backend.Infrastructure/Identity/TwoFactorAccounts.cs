using Backend.Application.Accounts;
using Backend.Application.Common.Abstractions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Backend.Infrastructure.Identity;

/// <summary>The two-factor authentication of the accounts stored by ASP.NET Core Identity.</summary>
public sealed class TwoFactorAccounts : ITwoFactorAccounts
{
    private const int RecoveryCodeCount = 10;

    private const int CodeDigits = 6;

    private readonly UserManager<User> _userManager;

    private readonly TwoFactorOptions _options;

    public TwoFactorAccounts(UserManager<User> userManager, IOptions<TwoFactorOptions> options)
    {
        _userManager = userManager;
        _options = options.Value;
    }

    public async Task<AuthenticatorSetup> ResetAuthenticatorKeyAsync(Guid userId)
    {
        var user = await FindRequiredAsync(userId);
        EnsureSucceeded(await _userManager.ResetAuthenticatorKeyAsync(user), "reset the authenticator key of");
        var key = await _userManager.GetAuthenticatorKeyAsync(user)
            ?? throw new InvalidOperationException($"The account {userId} has no authenticator key after its reset.");
        return new AuthenticatorSetup(key, AuthenticatorUri(user, key));
    }

    public async Task<IReadOnlyList<string>?> EnableAsync(Guid userId, string code)
    {
        var user = await FindRequiredAsync(userId);
        if (!await _userManager.VerifyTwoFactorTokenAsync(
                user, _userManager.Options.Tokens.AuthenticatorTokenProvider, AuthenticatorCodes.WithoutSeparators(code)))
        {
            return null;
        }

        EnsureSucceeded(await _userManager.SetTwoFactorEnabledAsync(user, enabled: true), "enable two-factor authentication of");
        return await CreateRecoveryCodesAsync(user);
    }

    public async Task DisableAsync(Guid userId)
    {
        var user = await FindRequiredAsync(userId);
        EnsureSucceeded(await _userManager.SetTwoFactorEnabledAsync(user, enabled: false), "disable two-factor authentication of");
        EnsureSucceeded(await _userManager.ResetAuthenticatorKeyAsync(user), "reset the authenticator key of");
    }

    public async Task<IReadOnlyList<string>> RenewRecoveryCodesAsync(Guid userId) =>
        await CreateRecoveryCodesAsync(await FindRequiredAsync(userId));

    public async Task<int> CountRecoveryCodesAsync(Guid userId) =>
        await _userManager.CountRecoveryCodesAsync(await FindRequiredAsync(userId));

    private async Task<IReadOnlyList<string>> CreateRecoveryCodesAsync(User user) =>
        [.. await _userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, RecoveryCodeCount)
            ?? throw new InvalidOperationException($"The recovery codes of the account {user.Id} could not be created.")];

    private string AuthenticatorUri(User user, string key)
    {
        var issuer = Uri.EscapeDataString(_options.Issuer);
        var account = Uri.EscapeDataString(user.Email
            ?? throw new InvalidOperationException("Every account has an email address."));
        return $"otpauth://totp/{issuer}:{account}?secret={key}&issuer={issuer}&digits={CodeDigits}";
    }

    private static void EnsureSucceeded(IdentityResult result, string action)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Could not {action} the account: {string.Join(", ", result.Errors.Select(error => error.Code))}.");
        }
    }

    private async Task<User> FindRequiredAsync(Guid userId) =>
        await _userManager.FindByIdAsync(userId.ToString())
        ?? throw new InvalidOperationException($"The account {userId} does not exist.");
}
