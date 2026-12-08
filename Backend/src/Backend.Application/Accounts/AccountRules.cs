using System.Net.Mail;
using Backend.Domain.Accounts;
using FluentValidation;

namespace Backend.Application.Accounts;

/// <summary>The validation rules shared by the account use cases.</summary>
public static class AccountRules
{
    public const int EmailMaxLength = 256;

    /// <summary>Requires a single, plain email address within the maximum length.</summary>
    /// <param name="rule">The rule of the email property.</param>
    /// <typeparam name="T">The validated command.</typeparam>
    /// <returns>The rule, for chaining.</returns>
    public static IRuleBuilderOptions<T, string> ValidEmail<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(IsValidEmail).WithErrorCode(AccountErrors.EmailInvalidCode);

    /// <summary>Requires a password that satisfies the password policy.</summary>
    /// <param name="rule">The rule of the password property.</param>
    /// <typeparam name="T">The validated command.</typeparam>
    /// <returns>The rule, for chaining.</returns>
    public static IRuleBuilderOptions<T, string> ValidPassword<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(IsValidPassword).WithErrorCode(AccountErrors.PasswordInvalidCode);

    /// <summary>Requires a password that satisfies the password policy, when one is given.</summary>
    /// <param name="rule">The rule of the optional password property.</param>
    /// <typeparam name="T">The validated command.</typeparam>
    /// <returns>The rule, for chaining.</returns>
    public static IRuleBuilderOptions<T, string?> ValidOptionalPassword<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(password => password is null || IsValidPassword(password)).WithErrorCode(AccountErrors.PasswordInvalidCode);

    private static bool IsValidEmail(string? email) =>
        email is { Length: > 0 and <= EmailMaxLength }
        && MailAddress.TryCreate(email, out var address)
        && address.Address == email;

    private static bool IsValidPassword(string? password) =>
        password is { Length: >= PasswordPolicy.MinLength and <= PasswordPolicy.MaxLength }
        && password.Any(char.IsLower)
        && password.Any(char.IsUpper)
        && password.Any(char.IsDigit);
}
