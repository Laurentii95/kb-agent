namespace Backend.Application.Accounts;

/// <summary>The outcome of checking the password of an account at sign-in.</summary>
public enum PasswordCheckOutcome
{
    /// <summary>The password is right and the email address is confirmed.</summary>
    Succeeded = 1,

    /// <summary>No account uses the email address, the password is wrong, or the account is locked out.</summary>
    InvalidCredentials = 2,

    /// <summary>The password is wrong and this failed attempt locked the account out.</summary>
    LockedOut = 3,

    /// <summary>The password is right, but the email address is not confirmed yet.</summary>
    EmailNotConfirmed = 4,
}
