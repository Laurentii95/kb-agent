using Backend.Domain.Audit;

namespace Backend.Domain.Tenants;

/// <summary>The details of an accepted invitation: the user who joined and their role.</summary>
/// <param name="UserId">The user who accepted the invitation.</param>
/// <param name="Role">The role the user received.</param>
public sealed record InvitationAcceptedMetadata(Guid UserId, TenantRole Role) : IAuditMetadata
{
    public static AuditEntityType EntityType => AuditEntityType.Invitation;
}
