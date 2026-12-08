using Backend.Application.Accounts;
using Backend.Domain.Accounts;

namespace Backend.Application.Common.Abstractions;

/// <summary>The user accounts, global to the platform, with their passwords and email tokens.</summary>
public interface IUserAccounts
{
    /// <summary>Finds the account of an email address.</summary>
    /// <param name="email">The email address.</param>
    /// <returns>The account, or <see langword="null"/> when no account uses the address.</returns>
    public Task<UserAccount?> FindByEmailAsync(string email);

    /// <summary>Finds an account by its identifier.</summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <returns>The account, or <see langword="null"/> when it does not exist.</returns>
    public Task<UserAccount?> FindByIdAsync(Guid userId);

    /// <summary>Creates an account with an unconfirmed email address; it is saved at once, in the current transaction.</summary>
    /// <param name="email">The email address, not used by another account.</param>
    /// <param name="password">The password, valid for the password policy.</param>
    /// <param name="language">The language of the user.</param>
    /// <returns>The new account.</returns>
    public Task<UserAccount> CreateAsync(string email, string password, Language language);

    /// <summary>
    /// Creates an account whose email address is already confirmed, because the caller proved they receive its emails;
    /// it is saved at once, in the current transaction.
    /// </summary>
    /// <param name="email">The email address, not used by another account.</param>
    /// <param name="password">The password, valid for the password policy.</param>
    /// <param name="language">The language of the user.</param>
    /// <returns>The new account.</returns>
    public Task<UserAccount> CreateConfirmedAsync(string email, string password, Language language);

    /// <summary>Changes the language and the color theme of an account; it is saved at once.</summary>
    /// <param name="userId">The existing account.</param>
    /// <param name="language">The new language.</param>
    /// <param name="theme">The new color theme.</param>
    /// <returns>A task completed once the preferences are saved.</returns>
    public Task ChangePreferencesAsync(Guid userId, Language language, Theme theme);

    /// <summary>
    /// Checks the password of an account at sign-in: a wrong password counts as a failed attempt, enough failed
    /// attempts lock the account out for a while, and a right password resets the count unless a second factor must
    /// still be verified.
    /// </summary>
    /// <param name="email">The email address of the account.</param>
    /// <param name="password">The password entered by the caller.</param>
    /// <returns>The outcome, with the account unless the credentials are invalid.</returns>
    public Task<PasswordCheck> CheckPasswordAsync(string email, string password);

    /// <summary>
    /// Confirms a change of the account of a signed-in user with their current password: a wrong password counts as a
    /// failed attempt, as at sign-in, a right one resets the count, and a locked-out account is never confirmed.
    /// </summary>
    /// <param name="userId">The existing account.</param>
    /// <param name="password">The password entered by the user.</param>
    /// <returns>The outcome: succeeded, invalid credentials, or locked out by this attempt.</returns>
    public Task<PasswordCheck> ConfirmPasswordAsync(Guid userId, string password);

    /// <summary>
    /// Checks the code of the authenticator app of an account with two-factor authentication: a wrong code counts as a
    /// failed attempt, like a wrong password, and a right code resets the count.
    /// </summary>
    /// <param name="userId">The account, whose password was already verified.</param>
    /// <param name="code">The code entered by the caller; spaces and hyphens are ignored.</param>
    /// <returns>The outcome, with the account unless the code is invalid.</returns>
    public Task<SecondFactorCheck> CheckAuthenticatorCodeAsync(Guid userId, string code);

    /// <summary>
    /// Checks and uses up a recovery code of an account with two-factor authentication: a wrong code counts as a
    /// failed attempt, like a wrong password, and a right code resets the count and can never be used again.
    /// </summary>
    /// <param name="userId">The account, whose password was already verified.</param>
    /// <param name="recoveryCode">The recovery code entered by the caller.</param>
    /// <returns>The outcome, with the account unless the code is invalid.</returns>
    public Task<SecondFactorCheck> CheckRecoveryCodeAsync(Guid userId, string recoveryCode);

    /// <summary>Creates the token that confirms the email address of an account.</summary>
    /// <param name="userId">The existing account.</param>
    /// <returns>The token, to be sent only to the address it confirms.</returns>
    public Task<string> CreateEmailConfirmationTokenAsync(Guid userId);

    /// <summary>Confirms the email address of an account with the token sent to it.</summary>
    /// <param name="userId">The account.</param>
    /// <param name="token">The token from the confirmation link.</param>
    /// <returns>Whether the address is confirmed; false when the account does not exist or the token is not valid.</returns>
    public Task<bool> ConfirmEmailAsync(Guid userId, string token);

    /// <summary>Sets a new password with the token sent to the account, and lifts any lockout.</summary>
    /// <param name="userId">The account.</param>
    /// <param name="token">The token from the password reset link.</param>
    /// <param name="newPassword">The new password, valid for the password policy.</param>
    /// <returns>Whether the password changed; false when the account does not exist or the token is not valid.</returns>
    public Task<bool> ResetPasswordAsync(Guid userId, string token, string newPassword);

    /// <summary>Creates the token that lets the owner of an account choose a new password.</summary>
    /// <param name="userId">The existing account.</param>
    /// <returns>The token, to be sent only to the email address of the account.</returns>
    public Task<string> CreatePasswordResetTokenAsync(Guid userId);
}
