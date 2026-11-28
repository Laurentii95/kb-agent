using Backend.Domain.Accounts;
using FluentValidation;

namespace Backend.Application.Accounts.LoginWithAuthenticatorCode;

/// <summary>Validates an authenticator code at sign-in: only its presence and length, never its value.</summary>
public sealed class LoginWithAuthenticatorCodeValidator : AbstractValidator<LoginWithAuthenticatorCodeCommand>
{
    private const int CodeMaxLength = 16;

    public LoginWithAuthenticatorCodeValidator()
    {
        RuleFor(command => command.Code)
            .Must(code => code is { Length: > 0 and <= CodeMaxLength })
            .WithErrorCode(AccountErrors.TwoFactorCodeInvalid.Code);
    }
}
