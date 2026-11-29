using Backend.Application.Common.Abstractions;
using Backend.Domain.Documents;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Documents.FailDocumentIngestion;

/// <summary>Marks a document whose ingestion kept failing as failed, unless it was deleted or ingested in the meantime.</summary>
public sealed class FailDocumentIngestionHandler : IRequestHandler<FailDocumentIngestionCommand>
{
    private readonly IAppDbContext _dbContext;

    private readonly TimeProvider _timeProvider;

    public FailDocumentIngestionHandler(IAppDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task Handle(FailDocumentIngestionCommand request, CancellationToken cancellationToken)
    {
        var document = await _dbContext.Documents.FirstOrDefaultAsync(candidate => candidate.Id == request.DocumentId, cancellationToken);
        if (document is null || document.Status is DocumentStatus.Ready or DocumentStatus.Failed)
        {
            return;
        }

        document.FailIngestion(DocumentFailureReason.ProcessingFailed, _timeProvider.GetUtcNow());
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
