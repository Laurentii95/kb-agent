using FluentValidation;

namespace Backend.Application.Members.ChangeMemberRole;

/// <summary>Validates a change of role.</summary>
public sealed class ChangeMemberRoleValidator : AbstractValidator<ChangeMemberRoleCommand>
{
    public ChangeMemberRoleValidator()
    {
        RuleFor(command => command.Role).AssignableRole();
    }
}
