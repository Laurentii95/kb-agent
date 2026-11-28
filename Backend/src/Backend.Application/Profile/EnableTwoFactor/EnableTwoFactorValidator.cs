using Backend.Domain.Accounts;
using FluentValidation;

namespace Backend.Application.Profile.EnableTwoFactor;

/// <summary>Validates the code that enables two-factor authentication: only its presence and length, never its value.</summary>
public sealed class EnableTwoFactorValidator : AbstractValidator<EnableTwoFactorCommand>
{
    private const int CodeMaxLength = 16;

    public EnableTwoFactorValidator()
    {
        RuleFor(command => command.Code)
            .Must(code => code is { Length: > 0 and <= CodeMaxLength })
            .WithErrorCode(AccountErrors.TwoFactorCodeInvalid.Code);
    }
}
