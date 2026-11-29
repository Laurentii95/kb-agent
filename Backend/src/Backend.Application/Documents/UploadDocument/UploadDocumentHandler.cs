using Backend.Application.Collections;
using Backend.Application.Common.Abstractions;
using Backend.Application.Documents.IngestDocument;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Collections;
using Backend.Domain.Common;
using Backend.Domain.Documents;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Documents.UploadDocument;

/// <summary>
/// Stores an uploaded file and creates its document, with the job that ingests it; only the contributors and the
/// managers of the collection upload documents.
/// </summary>
public sealed class UploadDocumentHandler : IRequestHandler<UploadDocumentCommand, Result<DocumentDto>>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    private readonly IObjectStorage _objectStorage;

    private readonly IAuditLog _auditLog;

    private readonly IJobQueue _jobQueue;

    private readonly TimeProvider _timeProvider;

    public UploadDocumentHandler(
        ICurrentUser currentUser,
        IAppDbContext dbContext,
        IObjectStorage objectStorage,
        IAuditLog auditLog,
        IJobQueue jobQueue,
        TimeProvider timeProvider)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
        _objectStorage = objectStorage;
        _auditLog = auditLog;
        _jobQueue = jobQueue;
        _timeProvider = timeProvider;
    }

    public async Task<Result<DocumentDto>> Handle(UploadDocumentCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { UserId: { } userId, TenantId: { } tenantId })
        {
            return AccountErrors.SessionInvalid;
        }

        var file = request.File ?? throw new InvalidOperationException("The presence of the file was not validated.");

        var readable = await _dbContext.ReadableBy(userId)
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Collection.Id == request.CollectionId, cancellationToken);
        if (readable is null)
        {
            return CollectionErrors.NotFound;
        }

        if (readable.Access < GrantLevel.Contributor)
        {
            return DocumentErrors.EditForbidden;
        }

        var format = DocumentFormats.FromFileName(file.Name)
            ?? throw new InvalidOperationException("The format of the file was not validated.");
        if (!await MatchesContentAsync(file.Content, format, cancellationToken))
        {
            return Error.Validation([new FieldError(nameof(UploadDocumentCommand.File), DocumentErrors.ContentInvalidCode)]);
        }

        var document = Document.Create(
            tenantId, request.CollectionId, DocumentRules.NormalizeName(file.Name), format, file.SizeBytes, userId,
            _timeProvider.GetUtcNow());
        await _objectStorage.PutAsync(document.StorageKey, file.Content, DocumentFormats.ContentTypeOf(format), cancellationToken);
        _dbContext.Documents.Add(document);
        _auditLog.Record(
            AuditAction.DocumentUploaded, document.Id, new DocumentUploadedMetadata(document.CollectionId, format, document.SizeBytes));
        _jobQueue.Enqueue(new IngestDocumentCommand(tenantId, document.Id));
        await _dbContext.SaveChangesAsync(cancellationToken);
        return DocumentDto.From(document, readable.Access);
    }

    private static async Task<bool> MatchesContentAsync(Stream content, DocumentFormat format, CancellationToken cancellationToken)
    {
        var header = new byte[DocumentFormats.ContentCheckLength];
        var length = await content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
        content.Position = 0;
        return DocumentFormats.MatchesContent(format, header.AsSpan(0, length));
    }
}
