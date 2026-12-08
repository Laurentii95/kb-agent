using Backend.Domain.Audit;

namespace Backend.Domain.Tenants;

/// <summary>The details of a revoked invitation: the entity id identifies the invitation, and nothing else is recorded.</summary>
public sealed record InvitationRevokedMetadata : IAuditMetadata
{
    public static AuditEntityType EntityType => AuditEntityType.Invitation;
}
