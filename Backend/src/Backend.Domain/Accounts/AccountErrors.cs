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
}
