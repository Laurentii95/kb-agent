using Backend.Domain.Audit;

namespace Backend.Domain.Tenants;

/// <summary>The details of a transfer of the ownership of a tenant: the previous owner, now an administrator, and the new owner.</summary>
/// <param name="PreviousOwnerUserId">The user who transferred the ownership.</param>
/// <param name="NewOwnerUserId">The user who received the ownership.</param>
public sealed record OwnershipTransferredMetadata(Guid PreviousOwnerUserId, Guid NewOwnerUserId) : IAuditMetadata
{
    public static AuditEntityType EntityType => AuditEntityType.Membership;
}
