using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Collections;
using Backend.Domain.Common;
using Backend.Domain.Documents;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Backend.Application.Documents.DeleteDocument;

/// <summary>
/// Deletes a document, then its file; only the contributors and the managers of its collection delete it. A file that
/// cannot be deleted is left to the cleanup of orphaned files.
/// </summary>
public sealed class DeleteDocumentHandler : IRequestHandler<DeleteDocumentCommand, Result>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    private readonly IObjectStorage _objectStorage;

    private readonly IAuditLog _auditLog;

    private readonly ILogger<DeleteDocumentHandler> _logger;

    public DeleteDocumentHandler(
        ICurrentUser currentUser,
        IAppDbContext dbContext,
        IObjectStorage objectStorage,
        IAuditLog auditLog,
        ILogger<DeleteDocumentHandler> logger)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
        _objectStorage = objectStorage;
        _auditLog = auditLog;
        _logger = logger;
    }

    public async Task<Result> Handle(DeleteDocumentCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { UserId: { } userId, TenantId: not null })
        {
            return AccountErrors.SessionInvalid;
        }

        var readable = await _dbContext.ReadableDocumentsBy(userId)
            .FirstOrDefaultAsync(candidate => candidate.Document.Id == request.Id, cancellationToken);
        if (readable is null)
        {
            return DocumentErrors.NotFound;
        }

        if (readable.Access < GrantLevel.Contributor)
        {
            return DocumentErrors.EditForbidden;
        }

        var document = readable.Document;
        _dbContext.Documents.Remove(document);
        _auditLog.Record(AuditAction.DocumentDeleted, document.Id, new DocumentDeletedMetadata(document.CollectionId));
        await _dbContext.SaveChangesAsync(cancellationToken);
        await DeleteFileAsync(document, cancellationToken);
        return Result.Success();
    }

    private async Task DeleteFileAsync(Document document, CancellationToken cancellationToken)
    {
        try
        {
            await _objectStorage.DeleteAsync(document.StorageKey, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogWarning(
                exception,
                "The file of the deleted document {DocumentId} was not deleted; it is left to the cleanup of orphaned files",
                document.Id);
        }
    }
}
