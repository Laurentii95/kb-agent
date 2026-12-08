using Backend.Domain.Accounts;
using FluentValidation;

namespace Backend.Application.Members.TransferOwnership;

/// <summary>Validates the current password that confirms the transfer: only its presence and length, never the password policy.</summary>
public sealed class TransferOwnershipValidator : AbstractValidator<TransferOwnershipCommand>
{
    public TransferOwnershipValidator()
    {
        RuleFor(command => command.Password)
            .Must(password => password is { Length: > 0 and <= PasswordPolicy.MaxLength })
            .WithErrorCode(AccountErrors.PasswordIncorrect.Code);
    }
}
