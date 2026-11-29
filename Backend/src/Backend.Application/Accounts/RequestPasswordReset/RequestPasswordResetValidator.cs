using Backend.Domain.Accounts;
using FluentValidation;

namespace Backend.Application.Accounts.RequestPasswordReset;

/// <summary>Validates a request for a password reset link.</summary>
public sealed class RequestPasswordResetValidator : AbstractValidator<RequestPasswordResetCommand>
{
    public RequestPasswordResetValidator()
    {
        RuleFor(command => command.Email).ValidEmail();
        RuleFor(command => command.App).IsInEnum().WithErrorCode(AccountErrors.AppInvalidCode);
    }
}
