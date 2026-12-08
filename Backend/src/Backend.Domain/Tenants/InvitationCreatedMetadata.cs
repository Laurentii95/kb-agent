using Backend.Domain.Audit;

namespace Backend.Domain.Tenants;

/// <summary>The details of a new invitation: the entity id identifies the invitation, never its address.</summary>
/// <param name="Role">The role the invited user receives.</param>
public sealed record InvitationCreatedMetadata(TenantRole Role) : IAuditMetadata
{
    public static AuditEntityType EntityType => AuditEntityType.Invitation;
}
