using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Collections;
using Backend.Domain.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Collections.UpdateCollection;

/// <summary>
/// Saves the new name and description of a collection; only its managers change it, and only from the version they
/// read.
/// </summary>
public sealed class UpdateCollectionHandler : IRequestHandler<UpdateCollectionCommand, Result<CollectionDto>>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    private readonly IAuditLog _auditLog;

    private readonly TimeProvider _timeProvider;

    public UpdateCollectionHandler(
        ICurrentUser currentUser, IAppDbContext dbContext, IAuditLog auditLog, TimeProvider timeProvider)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
        _auditLog = auditLog;
        _timeProvider = timeProvider;
    }

    public async Task<Result<CollectionDto>> Handle(UpdateCollectionCommand request, CancellationToken cancellationToken)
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

        if (readable.Collection.Version != request.Version)
        {
            return CommonErrors.ConcurrencyConflict;
        }

        var name = CollectionRules.NormalizeName(request.Name);
        if (await NameTakenByAnotherAsync(name, request.Id, cancellationToken))
        {
            return CollectionErrors.NameAlreadyExists;
        }

        readable.Collection.Update(name, CollectionRules.NormalizeDescription(request.Description), _timeProvider.GetUtcNow());
        _auditLog.Record(AuditAction.CollectionUpdated, request.Id, new CollectionUpdatedMetadata());
        return await SaveAsync(readable, cancellationToken);
    }

    private Task<bool> NameTakenByAnotherAsync(string name, Guid collectionId, CancellationToken cancellationToken)
    {
        var lowerName = name.ToLowerInvariant();
        return _dbContext.Collections.AnyAsync(
            collection => collection.Id != collectionId && collection.Name.ToLower() == lowerName, cancellationToken);
    }

    private async Task<Result<CollectionDto>> SaveAsync(ReadableCollection readable, CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return CommonErrors.ConcurrencyConflict;
        }

        return CollectionDto.From(readable.Collection, readable.Access);
    }
}
