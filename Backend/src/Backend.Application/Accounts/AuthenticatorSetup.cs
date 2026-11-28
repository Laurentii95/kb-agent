namespace Backend.Application.Accounts;

/// <summary>What the user needs to add the account to an authenticator app.</summary>
/// <param name="Key">The shared secret, for typing it into the app by hand.</param>
/// <param name="AuthenticatorUri">The otpauth URI with the secret, the issuer and the account, shown as a QR code.</param>
public sealed record AuthenticatorSetup(string Key, string AuthenticatorUri)
{
    public override string ToString() => nameof(AuthenticatorSetup);
}
