using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Collections;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Collections.CreateCollection;

/// <summary>
/// Creates a collection and grants its creator the manager level on it; only the owners and the administrators of
/// the tenant create collections.
/// </summary>
public sealed class CreateCollectionHandler : IRequestHandler<CreateCollectionCommand, Result<CollectionDto>>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    private readonly IAuditLog _auditLog;

    private readonly TimeProvider _timeProvider;

    public CreateCollectionHandler(
        ICurrentUser currentUser, IAppDbContext dbContext, IAuditLog auditLog, TimeProvider timeProvider)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
        _auditLog = auditLog;
        _timeProvider = timeProvider;
    }

    public async Task<Result<CollectionDto>> Handle(CreateCollectionCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { UserId: { } userId, TenantId: { } tenantId, TenantRole: { } role })
        {
            return AccountErrors.SessionInvalid;
        }

        if (role is not (TenantRole.Owner or TenantRole.Admin))
        {
            return CollectionErrors.CreateForbidden;
        }

        var name = CollectionRules.NormalizeName(request.Name);
        if (await NameExistsAsync(name, cancellationToken))
        {
            return CollectionErrors.NameAlreadyExists;
        }

        var now = _timeProvider.GetUtcNow();
        var collection = Collection.Create(tenantId, name, CollectionRules.NormalizeDescription(request.Description), userId, now);
        var grant = CollectionGrant.ForUser(collection, userId, GrantLevel.Manager, now);
        _dbContext.Collections.Add(collection);
        _dbContext.CollectionGrants.Add(grant);
        _auditLog.Record(AuditAction.CollectionCreated, collection.Id, new CollectionCreatedMetadata());
        _auditLog.Record(
            AuditAction.GrantCreated,
            grant.Id,
            new GrantCreatedMetadata(collection.Id, grant.PrincipalType, grant.PrincipalId, grant.Level));
        await _dbContext.SaveChangesAsync(cancellationToken);
        return CollectionDto.From(collection, grant.Level);
    }

    private Task<bool> NameExistsAsync(string name, CancellationToken cancellationToken)
    {
        var lowerName = name.ToLowerInvariant();
        return _dbContext.Collections.AnyAsync(collection => collection.Name.ToLower() == lowerName, cancellationToken);
    }
}
