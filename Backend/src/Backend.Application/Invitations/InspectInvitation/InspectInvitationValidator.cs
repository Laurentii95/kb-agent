using FluentValidation;

namespace Backend.Application.Invitations.InspectInvitation;

/// <summary>Validates the values of an invitation link.</summary>
public sealed class InspectInvitationValidator : AbstractValidator<InspectInvitationQuery>
{
    public InspectInvitationValidator()
    {
        RuleFor(query => query.TenantId).ValidLinkValue();
        RuleFor(query => query.InvitationId).ValidLinkValue();
        RuleFor(query => query.Token).ValidLinkValue();
    }
}
