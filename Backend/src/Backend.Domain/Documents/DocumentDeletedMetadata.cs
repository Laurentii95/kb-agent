using Backend.Domain.Audit;

namespace Backend.Domain.Documents;

/// <summary>The details of a document deleted event; the entity id identifies the document.</summary>
/// <param name="CollectionId">The collection the document belonged to.</param>
public sealed record DocumentDeletedMetadata(Guid CollectionId) : IAuditMetadata
{
    public static AuditEntityType EntityType => AuditEntityType.Document;
}
