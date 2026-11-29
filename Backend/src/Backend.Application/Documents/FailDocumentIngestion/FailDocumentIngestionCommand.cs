using Backend.Application.Common.Jobs;
using Backend.Application.Documents.IngestDocument;

namespace Backend.Application.Documents.FailDocumentIngestion;

/// <summary>Marks the ingestion of a document as failed after the last failed attempt of its ingestion job.</summary>
/// <param name="TenantId">The tenant of the document.</param>
/// <param name="DocumentId">The document whose ingestion failed.</param>
public sealed record FailDocumentIngestionCommand(Guid TenantId, Guid DocumentId) : ITenantJob, IFailureJob<IngestDocumentCommand>
{
    public static string JobType => "FailDocumentIngestion";

    public static IJob From(IngestDocumentCommand job) => new FailDocumentIngestionCommand(job.TenantId, job.DocumentId);
}
