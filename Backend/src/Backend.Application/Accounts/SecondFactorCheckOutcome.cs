namespace Backend.Application.Accounts;

/// <summary>The outcome of checking the second factor of a sign-in: an authenticator code or a recovery code.</summary>
public enum SecondFactorCheckOutcome
{
    /// <summary>The code is right.</summary>
    Succeeded = 1,

    /// <summary>The code is wrong, the account does not use two-factor authentication, or it is locked out.</summary>
    Invalid = 2,

    /// <summary>The code is wrong and this failed attempt locked the account out.</summary>
    LockedOut = 3,
}
