using Backend.Application.Accounts;

namespace Backend.Application.Common.Abstractions;

/// <summary>The two-factor authentication of the user accounts: the authenticator key and the recovery codes.</summary>
public interface ITwoFactorAccounts
{
    /// <summary>
    /// Gives an account a new authenticator key, so the codes of any app set up before stop working; it is saved at once.
    /// </summary>
    /// <param name="userId">The existing account.</param>
    /// <returns>The new key, with the URI that adds it to an authenticator app.</returns>
    public Task<AuthenticatorSetup> ResetAuthenticatorKeyAsync(Guid userId);

    /// <summary>
    /// Enables two-factor authentication once a code of the authenticator app proves it holds the current key, and
    /// creates a new set of recovery codes; it is saved at once.
    /// </summary>
    /// <param name="userId">The existing account.</param>
    /// <param name="code">The code shown by the authenticator app; spaces and hyphens are ignored.</param>
    /// <returns>The recovery codes, shown only this once; <see langword="null"/> when the code is not valid.</returns>
    public Task<IReadOnlyList<string>?> EnableAsync(Guid userId, string code);

    /// <summary>Disables two-factor authentication and replaces the authenticator key; it is saved at once.</summary>
    /// <param name="userId">The existing account.</param>
    /// <returns>A task completed once two-factor authentication is disabled.</returns>
    public Task DisableAsync(Guid userId);

    /// <summary>Replaces the recovery codes of an account with a new set; it is saved at once.</summary>
    /// <param name="userId">The existing account, with two-factor authentication enabled.</param>
    /// <returns>The new recovery codes, shown only this once.</returns>
    public Task<IReadOnlyList<string>> RenewRecoveryCodesAsync(Guid userId);

    /// <summary>Counts the recovery codes of an account not used yet.</summary>
    /// <param name="userId">The existing account.</param>
    /// <returns>The number of recovery codes left.</returns>
    public Task<int> CountRecoveryCodesAsync(Guid userId);
}
