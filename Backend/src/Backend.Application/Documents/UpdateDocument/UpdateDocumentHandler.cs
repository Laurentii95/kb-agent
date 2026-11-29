using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Collections;
using Backend.Domain.Common;
using Backend.Domain.Documents;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Documents.UpdateDocument;

/// <summary>
/// Saves the new name of a document; only the contributors and the managers of its collection change it, and only
/// from the version they read.
/// </summary>
public sealed class UpdateDocumentHandler : IRequestHandler<UpdateDocumentCommand, Result<DocumentDto>>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    private readonly IAuditLog _auditLog;

    private readonly TimeProvider _timeProvider;

    public UpdateDocumentHandler(
        ICurrentUser currentUser, IAppDbContext dbContext, IAuditLog auditLog, TimeProvider timeProvider)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
        _auditLog = auditLog;
        _timeProvider = timeProvider;
    }

    public async Task<Result<DocumentDto>> Handle(UpdateDocumentCommand request, CancellationToken cancellationToken)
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

        if (readable.Document.Version != request.Version)
        {
            return CommonErrors.ConcurrencyConflict;
        }

        readable.Document.Rename(DocumentRules.NormalizeName(request.Name), _timeProvider.GetUtcNow());
        _auditLog.Record(AuditAction.DocumentRenamed, request.Id, new DocumentRenamedMetadata(readable.Document.CollectionId));
        return await SaveAsync(readable, cancellationToken);
    }

    private async Task<Result<DocumentDto>> SaveAsync(ReadableDocument readable, CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return CommonErrors.ConcurrencyConflict;
        }

        return DocumentDto.From(readable.Document, readable.Access);
    }
}
