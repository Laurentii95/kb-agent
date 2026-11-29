using Backend.Domain.Audit;

namespace Backend.Domain.Collections;

/// <summary>The details of a grant creation: who received which access on which collection.</summary>
/// <param name="CollectionId">The collection the access is granted on.</param>
/// <param name="PrincipalType">The kind of principal who received the access.</param>
/// <param name="PrincipalId">The principal who received the access.</param>
/// <param name="Level">The level of access.</param>
public sealed record GrantCreatedMetadata(Guid CollectionId, PrincipalType PrincipalType, Guid PrincipalId, GrantLevel Level)
    : IAuditMetadata
{
    public static AuditEntityType EntityType => AuditEntityType.CollectionGrant;
}
