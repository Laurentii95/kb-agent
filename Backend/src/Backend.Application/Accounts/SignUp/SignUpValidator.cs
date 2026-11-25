using Backend.Domain.Accounts;
using Backend.Domain.Tenants;
using FluentValidation;

namespace Backend.Application.Accounts.SignUp;

/// <summary>Validates a sign-up.</summary>
public sealed class SignUpValidator : AbstractValidator<SignUpCommand>
{
    public SignUpValidator()
    {
        RuleFor(command => command.Email).ValidEmail();
        RuleFor(command => command.Password).ValidPassword();
        RuleFor(command => command.WorkspaceName).Must(IsValidWorkspaceName).WithErrorCode(AccountErrors.WorkspaceNameInvalidCode);
        RuleFor(command => command.Language).IsInEnum().WithErrorCode(AccountErrors.LanguageInvalidCode);
    }

    private static bool IsValidWorkspaceName(string? name) =>
        !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= Tenant.NameMaxLength;
}
