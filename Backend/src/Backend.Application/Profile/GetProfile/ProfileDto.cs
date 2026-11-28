using Backend.Domain.Accounts;

namespace Backend.Application.Profile.GetProfile;

/// <summary>The profile of the signed-in user: their preferences and the state of two-factor authentication.</summary>
/// <param name="Email">The email address of the user.</param>
/// <param name="Language">The language of the UI and of the emails.</param>
/// <param name="Theme">The color theme of the UI.</param>
/// <param name="TwoFactorEnabled">Whether signing in also requires an authenticator or recovery code.</param>
/// <param name="RecoveryCodesLeft">The recovery codes not used yet; none while two-factor authentication is disabled.</param>
public sealed record ProfileDto(
    string Email, Language Language, Theme Theme, bool TwoFactorEnabled, int RecoveryCodesLeft);
