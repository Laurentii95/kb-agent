using Backend.Domain.Audit;

namespace Backend.Domain.Collections;

/// <summary>The details of a collection created event: the entity id identifies the collection, and nothing else is recorded.</summary>
public sealed record CollectionCreatedMetadata : IAuditMetadata
{
    public static AuditEntityType EntityType => AuditEntityType.Collection;
}
