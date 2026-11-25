using Backend.Domain.Accounts;
using FluentValidation;

namespace Backend.Application.Accounts.ConfirmEmail;

/// <summary>Validates an email confirmation.</summary>
public sealed class ConfirmEmailValidator : AbstractValidator<ConfirmEmailCommand>
{
    public ConfirmEmailValidator()
    {
        RuleFor(command => command.UserId).NotEmpty().WithErrorCode(AccountErrors.ConfirmationLinkInvalid.Code);
        RuleFor(command => command.Token).NotEmpty().WithErrorCode(AccountErrors.ConfirmationLinkInvalid.Code);
    }
}
