using Backend.Application.Audit;
using Backend.Application.Common.Abstractions;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Audit;

/// <summary>The audit trail of the active tenant, joined with the accounts of the users who performed the actions.</summary>
public sealed class TenantAuditTrail : ITenantAuditTrail
{
    private readonly AppDbContext _dbContext;

    public TenantAuditTrail(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public IQueryable<AuditTrailEntry> Events =>
        from auditEvent in _dbContext.AuditEvents.AsNoTracking()
        join user in _dbContext.Users.AsNoTracking() on auditEvent.ActorId equals user.Id into actors
        from actor in actors.DefaultIfEmpty()
        select new AuditTrailEntry
        {
            Id = auditEvent.Id,
            ActorType = auditEvent.ActorType,
            ActorId = auditEvent.ActorId,
            ActorEmail = actor == null ? null : actor.Email,
            Action = auditEvent.Action,
            EntityType = auditEvent.EntityType,
            EntityId = auditEvent.EntityId,
            OccurredAt = auditEvent.OccurredAt,
        };
}
