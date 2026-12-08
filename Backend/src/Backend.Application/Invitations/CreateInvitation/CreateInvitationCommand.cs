using Backend.Domain.Common;
using Backend.Domain.Tenants;
using MediatR;

namespace Backend.Application.Invitations.CreateInvitation;

/// <summary>Invites an email address to join the active tenant with a role, and emails the invitation link.</summary>
/// <param name="Email">The address to invite.</param>
/// <param name="Role">The role the invited user receives: administrator or member.</param>
public sealed record CreateInvitationCommand(string Email, TenantRole Role) : IRequest<Result<InvitationDto>>
{
    public override string ToString() => nameof(CreateInvitationCommand);
}
