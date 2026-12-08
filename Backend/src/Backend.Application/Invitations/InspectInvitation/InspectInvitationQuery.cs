using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Invitations.InspectInvitation;

/// <summary>Reads the pending invitation of a link, before the invited user accepts it.</summary>
/// <param name="TenantId">The tenant, from the invitation link.</param>
/// <param name="InvitationId">The invitation, from the invitation link.</param>
/// <param name="Token">The token, from the invitation link.</param>
public sealed record InspectInvitationQuery(Guid TenantId, Guid InvitationId, string Token)
    : IRequest<Result<InvitationPreviewDto>>
{
    public override string ToString() => nameof(InspectInvitationQuery);
}
