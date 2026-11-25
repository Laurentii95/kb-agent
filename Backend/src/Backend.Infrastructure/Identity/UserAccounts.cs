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

    public async Task<UserAccount> CreateAsync(string email, string password, Language language)
    {
        var user = User.Create(email, language);
        var result = await _userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"The account could not be created: {string.Join(", ", result.Errors.Select(error => error.Code))}.");
        }

        return ToAccount(user);
    }

    public async Task<string> CreateEmailConfirmationTokenAsync(Guid userId) =>
        await _userManager.GenerateEmailConfirmationTokenAsync(await FindRequiredAsync(userId));

    public async Task<bool> ConfirmEmailAsync(Guid userId, string token) =>
        await _userManager.FindByIdAsync(userId.ToString()) is { } user
        && (await _userManager.ConfirmEmailAsync(user, token)).Succeeded;

    public async Task<string> CreatePasswordResetTokenAsync(Guid userId) =>
        await _userManager.GeneratePasswordResetTokenAsync(await FindRequiredAsync(userId));

    private static UserAccount ToAccount(User user) =>
        new(user.Id, user.Email ?? throw new InvalidOperationException("Every account has an email address."),
            user.Language, user.EmailConfirmed);

    private async Task<User> FindRequiredAsync(Guid userId) =>
        await _userManager.FindByIdAsync(userId.ToString())
        ?? throw new InvalidOperationException($"The account {userId} does not exist.");
}
