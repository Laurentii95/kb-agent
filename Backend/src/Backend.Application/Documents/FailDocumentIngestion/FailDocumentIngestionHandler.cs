using Backend.Application.Common.Abstractions;
using Backend.Domain.Documents;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Documents.FailDocumentIngestion;

/// <summary>
/// Marks a document whose ingestion kept failing as failed, unless it was deleted or ingested in the meantime, and
/// notifies it to the users watching the collection.
/// </summary>
public sealed class FailDocumentIngestionHandler : IRequestHandler<FailDocumentIngestionCommand>
{
    private readonly IAppDbContext _dbContext;

    private readonly IDocumentStatusNotifier _statusNotifier;

    private readonly TimeProvider _timeProvider;

    public FailDocumentIngestionHandler(IAppDbContext dbContext, IDocumentStatusNotifier statusNotifier, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _statusNotifier = statusNotifier;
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
        await _statusNotifier.NotifyAsync(document, cancellationToken);
    }
}
