using Backend.Application.Tenants;
using Backend.Domain.Accounts;
using FluentValidation;

namespace Backend.Application.Accounts.SignUp;

/// <summary>Validates a sign-up.</summary>
public sealed class SignUpValidator : AbstractValidator<SignUpCommand>
{
    public SignUpValidator()
    {
        RuleFor(command => command.Email).ValidEmail();
        RuleFor(command => command.Password).ValidPassword();
        RuleFor(command => command.WorkspaceName).Must(TenantRules.IsValidName).WithErrorCode(AccountErrors.WorkspaceNameInvalidCode);
        RuleFor(command => command.Language).IsInEnum().WithErrorCode(AccountErrors.LanguageInvalidCode);
    }
}
