using Backend.Domain.Accounts;
using Microsoft.Extensions.Options;

namespace Backend.Application.Accounts;

/// <summary>
/// Builds the links of the account emails, leading to the app the request came from, with the token in the fragment
/// so it never reaches server logs.
/// </summary>
public sealed class AccountLinks
{
    private const string EmailConfirmationPage = "confirm-email";

    private const string PasswordResetPage = "reset-password";

    private readonly Uri _webBaseUrl;

    private readonly Uri _adminBaseUrl;

    public AccountLinks(IOptions<AccountLinksOptions> options)
    {
        _webBaseUrl = new Uri(options.Value.WebBaseUrl);
        _adminBaseUrl = new Uri(options.Value.AdminBaseUrl);
    }

    /// <summary>Builds the link that confirms the email address of an account.</summary>
    /// <param name="app">The app the link leads to.</param>
    /// <param name="userId">The account.</param>
    /// <param name="token">The email confirmation token.</param>
    /// <returns>The link to the email confirmation page of the app.</returns>
    public Uri EmailConfirmation(ClientApp app, Guid userId, string token) => Link(app, EmailConfirmationPage, userId, token);

    /// <summary>Builds the link that lets the owner of an account choose a new password.</summary>
    /// <param name="app">The app the link leads to.</param>
    /// <param name="userId">The account.</param>
    /// <param name="token">The password reset token.</param>
    /// <returns>The link to the password reset page of the app.</returns>
    public Uri PasswordReset(ClientApp app, Guid userId, string token) => Link(app, PasswordResetPage, userId, token);

    private Uri Link(ClientApp app, string page, Guid userId, string token) =>
        new(BaseUrlOf(app), $"{page}#userId={userId}&token={Uri.EscapeDataString(token)}");

    private Uri BaseUrlOf(ClientApp app) => app switch
    {
        ClientApp.Web => _webBaseUrl,
        ClientApp.Admin => _adminBaseUrl,
        _ => throw new ArgumentOutOfRangeException(nameof(app), app, "Unknown client app."),
    };
}
