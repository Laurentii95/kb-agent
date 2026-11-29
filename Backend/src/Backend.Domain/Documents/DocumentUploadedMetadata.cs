using Backend.Domain.Audit;

namespace Backend.Domain.Documents;

/// <summary>The details of a document uploaded event; the entity id identifies the document.</summary>
/// <param name="CollectionId">The collection the document was uploaded to.</param>
/// <param name="Format">The format of the file.</param>
/// <param name="SizeBytes">The size of the file.</param>
public sealed record DocumentUploadedMetadata(Guid CollectionId, DocumentFormat Format, long SizeBytes) : IAuditMetadata
{
    public static AuditEntityType EntityType => AuditEntityType.Document;
}
