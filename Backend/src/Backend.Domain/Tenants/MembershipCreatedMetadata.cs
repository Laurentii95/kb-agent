using Backend.Domain.Audit;

namespace Backend.Domain.Tenants;

/// <summary>The details of a new membership: the user who joined and their role.</summary>
/// <param name="UserId">The user who joined the tenant.</param>
/// <param name="Role">The role of the user in the tenant.</param>
public sealed record MembershipCreatedMetadata(Guid UserId, TenantRole Role) : IAuditMetadata
{
    public static AuditEntityType EntityType => AuditEntityType.Membership;
}
