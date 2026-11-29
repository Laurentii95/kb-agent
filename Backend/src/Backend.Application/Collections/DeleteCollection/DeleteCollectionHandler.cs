using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Collections;
using Backend.Domain.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Collections.DeleteCollection;

/// <summary>Deletes an empty collection and its grants; only its managers delete it.</summary>
public sealed class DeleteCollectionHandler : IRequestHandler<DeleteCollectionCommand, Result>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    private readonly IAuditLog _auditLog;

    public DeleteCollectionHandler(ICurrentUser currentUser, IAppDbContext dbContext, IAuditLog auditLog)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
        _auditLog = auditLog;
    }

    public async Task<Result> Handle(DeleteCollectionCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { UserId: { } userId, TenantId: not null })
        {
            return AccountErrors.SessionInvalid;
        }

        var readable = await _dbContext.ReadableBy(userId)
            .FirstOrDefaultAsync(candidate => candidate.Collection.Id == request.Id, cancellationToken);
        if (readable is null)
        {
            return CollectionErrors.NotFound;
        }

        if (readable.Access < GrantLevel.Manager)
        {
            return CollectionErrors.ManageForbidden;
        }

        if (await _dbContext.Documents.AnyAsync(document => document.CollectionId == request.Id, cancellationToken))
        {
            return CollectionErrors.NotEmpty;
        }

        _dbContext.Collections.Remove(readable.Collection);
        _auditLog.Record(AuditAction.CollectionDeleted, request.Id, new CollectionDeletedMetadata());
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
