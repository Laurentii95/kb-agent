using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Invitations.RevokeInvitation;

/// <summary>Revokes a pending invitation to join the active tenant, so its link stops working.</summary>
/// <param name="InvitationId">The invitation.</param>
public sealed record RevokeInvitationCommand(Guid InvitationId) : IRequest<Result>;
