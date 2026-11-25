using Backend.Domain.Accounts;
using FluentValidation;

namespace Backend.Application.Accounts.Login;

/// <summary>Validates a sign-in: only the presence and length of the credentials, never the password policy.</summary>
public sealed class LoginValidator : AbstractValidator<LoginCommand>
{
    public LoginValidator()
    {
        RuleFor(command => command.Email)
            .Must(email => email is { Length: > 0 and <= AccountRules.EmailMaxLength })
            .WithErrorCode(AccountErrors.InvalidCredentials.Code);
        RuleFor(command => command.Password)
            .Must(password => password is { Length: > 0 and <= PasswordPolicy.MaxLength })
            .WithErrorCode(AccountErrors.InvalidCredentials.Code);
    }
}
