using Backend.Domain.Common;

namespace Backend.Domain.Accounts;

/// <summary>The errors of the account use cases.</summary>
public static class AccountErrors
{
    public const string EmailInvalidCode = "accounts.email_invalid";

    public const string PasswordInvalidCode = "accounts.password_invalid";

    public const string WorkspaceNameInvalidCode = "accounts.workspace_name_invalid";

    public const string LanguageInvalidCode = "accounts.language_invalid";

    public const string ThemeInvalidCode = "accounts.theme_invalid";

    public const string AppInvalidCode = "accounts.app_invalid";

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

    /// <summary>The authenticator code is wrong or expired, or the account is locked out: the caller is never told which.</summary>
    public static readonly Error TwoFactorCodeInvalid = Error.Failure("accounts.two_factor_code_invalid");

    /// <summary>The recovery code is wrong or already used, or the account is locked out: the caller is never told which.</summary>
    public static readonly Error RecoveryCodeInvalid = Error.Failure("accounts.recovery_code_invalid");

    /// <summary>No two-factor step is pending: it was never started, or it expired before the second factor arrived.</summary>
    public static readonly Error TwoFactorStepExpired = Error.Failure("accounts.two_factor_step_expired");

    /// <summary>The password entered to confirm a change of the account is wrong.</summary>
    public static readonly Error PasswordIncorrect = Error.Failure("accounts.password_incorrect");

    /// <summary>Two-factor authentication is already enabled on the account.</summary>
    public static readonly Error TwoFactorAlreadyEnabled = Error.Conflict("accounts.two_factor_already_enabled");

    /// <summary>Two-factor authentication is not enabled on the account.</summary>
    public static readonly Error TwoFactorNotEnabled = Error.Conflict("accounts.two_factor_not_enabled");
}
