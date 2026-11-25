using Backend.Domain.Common;

namespace Backend.Domain.Accounts;

/// <summary>The errors of the account use cases.</summary>
public static class AccountErrors
{
    public const string EmailInvalidCode = "accounts.email_invalid";

    public const string PasswordInvalidCode = "accounts.password_invalid";

    public const string WorkspaceNameInvalidCode = "accounts.workspace_name_invalid";

    public const string LanguageInvalidCode = "accounts.language_invalid";

    /// <summary>The email confirmation link is wrong, already used or expired.</summary>
    public static readonly Error ConfirmationLinkInvalid = Error.Failure("accounts.confirmation_link_invalid");

    /// <summary>The email address or the password is wrong, or the account is locked out: the caller is never told which.</summary>
    public static readonly Error InvalidCredentials = Error.Failure("accounts.invalid_credentials");

    /// <summary>The password is right, but the email address is not confirmed yet.</summary>
    public static readonly Error EmailNotConfirmed = Error.Failure("accounts.email_not_confirmed");

    /// <summary>The session no longer matches a membership of the user, for instance because it was revoked.</summary>
    public static readonly Error SessionInvalid = Error.Forbidden("accounts.session_invalid");

    /// <summary>The password reset link is wrong, already used or expired.</summary>
    public static readonly Error ResetLinkInvalid = Error.Failure("accounts.reset_link_invalid");
}
