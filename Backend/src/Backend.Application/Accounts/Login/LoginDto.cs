namespace Backend.Application.Accounts.Login;

/// <summary>The outcome of valid credentials at sign-in.</summary>
/// <param name="TwoFactorRequired">
/// Whether the user is not signed in yet, because an authenticator or recovery code must be verified first.
/// </param>
public sealed record LoginDto(bool TwoFactorRequired);
