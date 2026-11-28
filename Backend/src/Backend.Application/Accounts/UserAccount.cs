using Backend.Domain.Accounts;

namespace Backend.Application.Accounts;

/// <summary>A user account, as the account use cases see it.</summary>
/// <param name="Id">The identifier of the user.</param>
/// <param name="Email">The email address, also used to sign in.</param>
/// <param name="Language">The language of the user.</param>
/// <param name="Theme">The color theme of the UI chosen by the user.</param>
/// <param name="EmailConfirmed">Whether the user confirmed the email address.</param>
/// <param name="TwoFactorEnabled">Whether signing in also requires an authenticator or recovery code.</param>
public sealed record UserAccount(Guid Id, string Email, Language Language, Theme Theme, bool EmailConfirmed, bool TwoFactorEnabled);
