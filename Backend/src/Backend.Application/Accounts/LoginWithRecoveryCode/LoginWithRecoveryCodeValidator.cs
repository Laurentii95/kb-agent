using Backend.Domain.Accounts;
using FluentValidation;

namespace Backend.Application.Accounts.LoginWithRecoveryCode;

/// <summary>Validates a recovery code at sign-in: only its presence and length, never its value.</summary>
public sealed class LoginWithRecoveryCodeValidator : AbstractValidator<LoginWithRecoveryCodeCommand>
{
    private const int RecoveryCodeMaxLength = 32;

    public LoginWithRecoveryCodeValidator()
    {
        RuleFor(command => command.RecoveryCode)
            .Must(code => code is { Length: > 0 and <= RecoveryCodeMaxLength })
            .WithErrorCode(AccountErrors.RecoveryCodeInvalid.Code);
    }
}
