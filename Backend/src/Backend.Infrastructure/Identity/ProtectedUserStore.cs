using System.Security.Cryptography;
using System.Text;
using Backend.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace Backend.Infrastructure.Identity;

/// <summary>
/// The Identity store of the user accounts, keeping the two-factor secrets unreadable at rest: the authenticator key is
/// encrypted with Data Protection, and the recovery codes are stored as hashes.
/// </summary>
public sealed class ProtectedUserStore : UserOnlyStore<User, AppDbContext, Guid>
{
    private const string AuthenticatorKeyPurpose = "Backend.Identity.AuthenticatorKey";

    private readonly IDataProtector _authenticatorKeyProtector;

    public ProtectedUserStore(AppDbContext context, IDataProtectionProvider dataProtectionProvider)
        : base(context)
    {
        _authenticatorKeyProtector = dataProtectionProvider.CreateProtector(AuthenticatorKeyPurpose);
    }

    public override Task SetAuthenticatorKeyAsync(User user, string key, CancellationToken cancellationToken) =>
        base.SetAuthenticatorKeyAsync(user, _authenticatorKeyProtector.Protect(key), cancellationToken);

    public override async Task<string?> GetAuthenticatorKeyAsync(User user, CancellationToken cancellationToken) =>
        await base.GetAuthenticatorKeyAsync(user, cancellationToken) is { } protectedKey
            ? _authenticatorKeyProtector.Unprotect(protectedKey)
            : null;

    public override Task ReplaceCodesAsync(
        User user, IEnumerable<string> recoveryCodes, CancellationToken cancellationToken) =>
        base.ReplaceCodesAsync(user, recoveryCodes.Select(HashRecoveryCode), cancellationToken);

    public override Task<bool> RedeemCodeAsync(User user, string code, CancellationToken cancellationToken) =>
        base.RedeemCodeAsync(user, HashRecoveryCode(code), cancellationToken);

    private static string HashRecoveryCode(string code) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code.Trim().ToUpperInvariant())));
}
