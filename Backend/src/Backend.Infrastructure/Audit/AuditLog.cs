using System.Diagnostics;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Audit;
using Backend.Infrastructure.Persistence;

namespace Backend.Infrastructure.Audit;

/// <summary>The audit trail stored in the application database, saved in the same transaction as the change it describes.</summary>
public sealed class AuditLog : IAuditLog
{
    private readonly AppDbContext _dbContext;

    private readonly ICurrentUser _currentUser;

    private readonly TimeProvider _timeProvider;

    public AuditLog(AppDbContext dbContext, ICurrentUser currentUser, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public void Record<TMetadata>(AuditAction action, Guid entityId, TMetadata metadata)
        where TMetadata : IAuditMetadata
    {
        var tenantId = _currentUser.TenantId
            ?? throw new InvalidOperationException("Audit events are recorded only in an active tenant.");

        _dbContext.AuditEvents.Add(AuditEvent.Create(
            tenantId, Actor(), action, entityId, metadata, Activity.Current?.TraceId.ToHexString(), _timeProvider.GetUtcNow()));
    }

    private (AuditActorType Type, Guid? Id) Actor() =>
        _currentUser.UserId is { } userId ? (AuditActorType.User, userId) : (AuditActorType.System, null);
}
