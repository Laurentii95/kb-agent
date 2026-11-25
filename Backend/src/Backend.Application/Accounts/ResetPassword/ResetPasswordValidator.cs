using Backend.Domain.Accounts;
using FluentValidation;

namespace Backend.Application.Accounts.ResetPassword;

/// <summary>Validates a password reset.</summary>
public sealed class ResetPasswordValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordValidator()
    {
        RuleFor(command => command.UserId).NotEmpty().WithErrorCode(AccountErrors.ResetLinkInvalid.Code);
        RuleFor(command => command.Token).NotEmpty().WithErrorCode(AccountErrors.ResetLinkInvalid.Code);
        RuleFor(command => command.NewPassword).ValidPassword();
    }
}
