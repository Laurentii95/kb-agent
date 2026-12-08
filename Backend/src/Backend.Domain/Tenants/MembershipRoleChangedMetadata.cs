using Backend.Domain.Audit;

namespace Backend.Domain.Tenants;

/// <summary>The details of a change of role: the member and their role before and after.</summary>
/// <param name="UserId">The user whose role changed.</param>
/// <param name="PreviousRole">The role before the change.</param>
/// <param name="Role">The role after the change.</param>
public sealed record MembershipRoleChangedMetadata(Guid UserId, TenantRole PreviousRole, TenantRole Role) : IAuditMetadata
{
    public static AuditEntityType EntityType => AuditEntityType.Membership;
}
