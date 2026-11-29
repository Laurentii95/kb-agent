using Backend.Domain.Audit;

namespace Backend.Domain.Documents;

/// <summary>The details of a document renamed event; the entity id identifies the document, and the name is never recorded.</summary>
/// <param name="CollectionId">The collection of the document.</param>
public sealed record DocumentRenamedMetadata(Guid CollectionId) : IAuditMetadata
{
    public static AuditEntityType EntityType => AuditEntityType.Document;
}
