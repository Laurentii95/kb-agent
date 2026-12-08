using Backend.Application.Accounts;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Microsoft.AspNetCore.Identity;

namespace Backend.Infrastructure.Identity;

/// <summary>The user accounts stored by ASP.NET Core Identity in the application database.</summary>
public sealed class UserAccounts : IUserAccounts
{
    private readonly UserManager<User> _userManager;

    public UserAccounts(UserManager<User> userManager)
    {
        _userManager = userManager;
    }

    public async Task<UserAccount?> FindByEmailAsync(string email) =>
        await _userManager.FindByEmailAsync(email) is { } user ? ToAccount(user) : null;

    public async Task<UserAccount?> FindByIdAsync(Guid userId) =>
        await _userManager.FindByIdAsync(userId.ToString()) is { } user ? ToAccount(user) : null;

    public Task<UserAccount> CreateAsync(string email, string password, Language language) =>
        StoreNewAsync(User.Create(email, language), password);

    public Task<UserAccount> CreateConfirmedAsync(string email, string password, Language language) =>
        StoreNewAsync(User.CreateConfirmed(email, language), password);

    public async Task ChangePreferencesAsync(Guid userId, Language language, Theme theme)
    {
        var user = await FindRequiredAsync(userId);
        user.ChangePreferences(language, theme);
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"The preferences of {userId} could not be saved: {string.Join(", ", result.Errors.Select(error => error.Code))}.");
        }
    }

    public async Task<PasswordCheck> CheckPasswordAsync(string email, string password)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user is null)
        {
            SpendHashingTime(password);
            return new PasswordCheck(PasswordCheckOutcome.InvalidCredentials, null);
        }

        if (await FailedPasswordCheckAsync(user, password) is { } failed)
        {
            return failed;
        }

        if (!user.EmailConfirmed)
        {
            return new PasswordCheck(PasswordCheckOutcome.EmailNotConfirmed, ToAccount(user));
        }

        if (!user.TwoFactorEnabled)
        {
            await _userManager.ResetAccessFailedCountAsync(user);
        }

        return new PasswordCheck(PasswordCheckOutcome.Succeeded, ToAccount(user));
    }

    public async Task<PasswordCheck> ConfirmPasswordAsync(Guid userId, string password)
    {
        var user = await FindRequiredAsync(userId);
        if (await FailedPasswordCheckAsync(user, password) is { } failed)
        {
            return failed;
        }

        await _userManager.ResetAccessFailedCountAsync(user);
        return new PasswordCheck(PasswordCheckOutcome.Succeeded, ToAccount(user));
    }

    public Task<SecondFactorCheck> CheckAuthenticatorCodeAsync(Guid userId, string code) =>
        CheckSecondFactorAsync(userId, user => _userManager.VerifyTwoFactorTokenAsync(
            user, _userManager.Options.Tokens.AuthenticatorTokenProvider, AuthenticatorCodes.WithoutSeparators(code)));

    public Task<SecondFactorCheck> CheckRecoveryCodeAsync(Guid userId, string recoveryCode) =>
        CheckSecondFactorAsync(userId,
            async user => (await _userManager.RedeemTwoFactorRecoveryCodeAsync(user, recoveryCode)).Succeeded);

    public async Task<string> CreateEmailConfirmationTokenAsync(Guid userId) =>
        await _userManager.GenerateEmailConfirmationTokenAsync(await FindRequiredAsync(userId));

    public async Task<bool> ConfirmEmailAsync(Guid userId, string token) =>
        await _userManager.FindByIdAsync(userId.ToString()) is { } user
        && (await _userManager.ConfirmEmailAsync(user, token)).Succeeded;

    public async Task<bool> ResetPasswordAsync(Guid userId, string token, string newPassword)
    {
        if (await _userManager.FindByIdAsync(userId.ToString()) is not { } user
            || !(await _userManager.ResetPasswordAsync(user, token, newPassword)).Succeeded)
        {
            return false;
        }

        await _userManager.SetLockoutEndDateAsync(user, lockoutEnd: null);
        await _userManager.ResetAccessFailedCountAsync(user);
        return true;
    }

    public async Task<string> CreatePasswordResetTokenAsync(Guid userId) =>
        await _userManager.GeneratePasswordResetTokenAsync(await FindRequiredAsync(userId));

    private async Task<UserAccount> StoreNewAsync(User user, string password)
    {
        var result = await _userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"The account could not be created: {string.Join(", ", result.Errors.Select(error => error.Code))}.");
        }

        return ToAccount(user);
    }

    private async Task<PasswordCheck?> FailedPasswordCheckAsync(User user, string password)
    {
        if (await _userManager.IsLockedOutAsync(user))
        {
            return new PasswordCheck(PasswordCheckOutcome.InvalidCredentials, null);
        }

        if (await _userManager.CheckPasswordAsync(user, password))
        {
            return null;
        }

        await _userManager.AccessFailedAsync(user);
        return await _userManager.IsLockedOutAsync(user)
            ? new PasswordCheck(PasswordCheckOutcome.LockedOut, ToAccount(user))
            : new PasswordCheck(PasswordCheckOutcome.InvalidCredentials, null);
    }

    private async Task<SecondFactorCheck> CheckSecondFactorAsync(Guid userId, Func<User, Task<bool>> verify)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is not { TwoFactorEnabled: true } || await _userManager.IsLockedOutAsync(user))
        {
            return new SecondFactorCheck(SecondFactorCheckOutcome.Invalid, null);
        }

        if (!await verify(user))
        {
            await _userManager.AccessFailedAsync(user);
            return await _userManager.IsLockedOutAsync(user)
                ? new SecondFactorCheck(SecondFactorCheckOutcome.LockedOut, ToAccount(user))
                : new SecondFactorCheck(SecondFactorCheckOutcome.Invalid, null);
        }

        await _userManager.ResetAccessFailedCountAsync(user);
        return new SecondFactorCheck(SecondFactorCheckOutcome.Succeeded, ToAccount(user));
    }

    private void SpendHashingTime(string password) =>
        _userManager.PasswordHasher.HashPassword(User.Create(string.Empty, Language.En), password);

    private static UserAccount ToAccount(User user) =>
        new(user.Id, user.Email ?? throw new InvalidOperationException("Every account has an email address."),
            user.Language, user.Theme, user.EmailConfirmed, user.TwoFactorEnabled);

    private async Task<User> FindRequiredAsync(Guid userId) =>
        await _userManager.FindByIdAsync(userId.ToString())
        ?? throw new InvalidOperationException($"The account {userId} does not exist.");
}
