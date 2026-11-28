using Backend.Domain.Accounts;
using FluentValidation;

namespace Backend.Application.Profile.RenewRecoveryCodes;

/// <summary>Validates the current password that confirms the change: only its presence and length, never the password policy.</summary>
public sealed class RenewRecoveryCodesValidator : AbstractValidator<RenewRecoveryCodesCommand>
{
    public RenewRecoveryCodesValidator()
    {
        RuleFor(command => command.Password)
            .Must(password => password is { Length: > 0 and <= PasswordPolicy.MaxLength })
            .WithErrorCode(AccountErrors.PasswordIncorrect.Code);
    }
}
