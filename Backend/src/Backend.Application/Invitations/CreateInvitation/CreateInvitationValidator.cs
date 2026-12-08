using Backend.Application.Accounts;
using FluentValidation;

namespace Backend.Application.Invitations.CreateInvitation;

/// <summary>Validates an invitation.</summary>
public sealed class CreateInvitationValidator : AbstractValidator<CreateInvitationCommand>
{
    public CreateInvitationValidator()
    {
        RuleFor(command => command.Email).ValidEmail();
        RuleFor(command => command.Role).InvitableRole();
    }
}
