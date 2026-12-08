using Backend.Application.Accounts;
using Backend.Domain.Accounts;
using FluentValidation;

namespace Backend.Application.Invitations.AcceptInvitation;

/// <summary>Validates the values of the invitation link and, when given, the password and the language of a new account.</summary>
public sealed class AcceptInvitationValidator : AbstractValidator<AcceptInvitationCommand>
{
    public AcceptInvitationValidator()
    {
        RuleFor(command => command.TenantId).ValidLinkValue();
        RuleFor(command => command.InvitationId).ValidLinkValue();
        RuleFor(command => command.Token).ValidLinkValue();
        RuleFor(command => command.Password).ValidOptionalPassword();
        RuleFor(command => command.Language).IsInEnum().WithErrorCode(AccountErrors.LanguageInvalidCode);
    }
}
