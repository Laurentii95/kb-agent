using Backend.Application.Common.Jobs;

namespace Backend.Application.Documents.IngestDocument;

/// <summary>Ingests an uploaded document in the worker, so it can be searched; enqueued in the same transaction as the upload.</summary>
/// <param name="TenantId">The tenant of the document.</param>
/// <param name="DocumentId">The document to ingest.</param>
public sealed record IngestDocumentCommand(Guid TenantId, Guid DocumentId) : ITenantJob
{
    public static string JobType => "IngestDocument";
}
