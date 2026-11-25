namespace Backend.Domain.Accounts;

/// <summary>The length limits of a password; it also requires a lowercase letter, an uppercase letter and a digit.</summary>
public static class PasswordPolicy
{
    public const int MinLength = 12;

    public const int MaxLength = 128;
}
