using Backend.Application.Audit;

namespace Backend.Application.Common.Abstractions;

/// <summary>The audit trail of the active tenant, with the email addresses of the users who performed the actions.</summary>
public interface ITenantAuditTrail
{
    /// <summary>The events of the active tenant, read-only; events of other tenants are never included.</summary>
    public IQueryable<AuditTrailEntry> Events { get; }
}
