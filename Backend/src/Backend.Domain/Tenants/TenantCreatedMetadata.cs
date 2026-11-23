using Backend.Domain.Audit;

namespace Backend.Domain.Tenants;

/// <summary>The details of a tenant creation: the user who owns the new tenant.</summary>
/// <param name="OwnerId">The user who created the tenant and became its owner.</param>
public sealed record TenantCreatedMetadata(Guid OwnerId) : IAuditMetadata
{
    public static AuditEntityType EntityType => AuditEntityType.Tenant;
}
