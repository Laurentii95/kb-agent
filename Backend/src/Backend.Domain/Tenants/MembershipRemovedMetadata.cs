using Backend.Domain.Audit;

namespace Backend.Domain.Tenants;

/// <summary>The details of a removed membership: the user who left the tenant and the role they had.</summary>
/// <param name="UserId">The user removed from the tenant.</param>
/// <param name="Role">The role the user had.</param>
public sealed record MembershipRemovedMetadata(Guid UserId, TenantRole Role) : IAuditMetadata
{
    public static AuditEntityType EntityType => AuditEntityType.Membership;
}
