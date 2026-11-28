namespace Backend.Infrastructure.Identity;

/// <summary>The codes users type from their authenticator app.</summary>
internal static class AuthenticatorCodes
{
    /// <summary>Removes the spaces and hyphens users type to group the digits of a code.</summary>
    /// <param name="code">The code as typed.</param>
    /// <returns>The digits of the code.</returns>
    public static string WithoutSeparators(string code) =>
        code.Replace(" ", string.Empty).Replace("-", string.Empty);
}
