using Microsoft.Extensions.Options;

namespace Backend.Application.Accounts;

/// <summary>Builds the links of the account emails, with the token in the fragment so it never reaches server logs.</summary>
public sealed class AccountLinks
{
    private const string EmailConfirmationPage = "confirm-email";

    private const string PasswordResetPage = "reset-password";

    private readonly Uri _adminBaseUrl;

    public AccountLinks(IOptions<AccountLinksOptions> options)
    {
        _adminBaseUrl = new Uri(options.Value.AdminBaseUrl);
    }

    /// <summary>Builds the link that confirms the email address of an account.</summary>
    /// <param name="userId">The account.</param>
    /// <param name="token">The email confirmation token.</param>
    /// <returns>The link to the email confirmation page of the admin app.</returns>
    public Uri EmailConfirmation(Guid userId, string token) => Link(EmailConfirmationPage, userId, token);

    /// <summary>Builds the link that lets the owner of an account choose a new password.</summary>
    /// <param name="userId">The account.</param>
    /// <param name="token">The password reset token.</param>
    /// <returns>The link to the password reset page of the admin app.</returns>
    public Uri PasswordReset(Guid userId, string token) => Link(PasswordResetPage, userId, token);

    private Uri Link(string page, Guid userId, string token) =>
        new(_adminBaseUrl, $"{page}#userId={userId}&token={Uri.EscapeDataString(token)}");
}
