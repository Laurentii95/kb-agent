using Backend.Domain.Audit;

namespace Backend.Application.Common.Abstractions;

/// <summary>The audit trail of the active tenant, written by handlers together with the change they describe.</summary>
public interface IAuditLog
{
    /// <summary>Records an action of the current user in the active tenant; it is saved with the next save of the changes.</summary>
    /// <param name="action">What was done.</param>
    /// <param name="entityId">The entity the action applies to.</param>
    /// <param name="metadata">The details of the action: identifiers and enum values only.</param>
    /// <typeparam name="TMetadata">The metadata record of the action.</typeparam>
    public void Record<TMetadata>(AuditAction action, Guid entityId, TMetadata metadata)
        where TMetadata : IAuditMetadata;
}
