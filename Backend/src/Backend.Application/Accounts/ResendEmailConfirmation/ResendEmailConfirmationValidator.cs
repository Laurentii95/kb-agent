using Backend.Domain.Accounts;
using FluentValidation;

namespace Backend.Application.Accounts.ResendEmailConfirmation;

/// <summary>Validates a request to send the email confirmation link again.</summary>
public sealed class ResendEmailConfirmationValidator : AbstractValidator<ResendEmailConfirmationCommand>
{
    public ResendEmailConfirmationValidator()
    {
        RuleFor(command => command.Email).ValidEmail();
        RuleFor(command => command.App).IsInEnum().WithErrorCode(AccountErrors.AppInvalidCode);
    }
}
