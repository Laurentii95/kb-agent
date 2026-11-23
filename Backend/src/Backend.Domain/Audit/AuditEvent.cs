using System.Text.Json;

namespace Backend.Domain.Audit;

/// <summary>A record of who did what and when on a tenant's data; never changed once written.</summary>
public sealed class AuditEvent
{
    private AuditEvent()
    {
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public AuditActorType ActorType { get; private set; }

    public Guid? ActorId { get; private set; }

    public AuditAction Action { get; private set; }

    public AuditEntityType EntityType { get; private set; }

    public Guid EntityId { get; private set; }

    public JsonDocument Metadata { get; private set; } = JsonDocument.Parse("{}");

    public string? TraceId { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    /// <summary>Records an action with a new identifier.</summary>
    /// <param name="tenantId">The tenant whose data the action concerns.</param>
    /// <param name="actor">Who performed the action, and their identifier when they have one.</param>
    /// <param name="action">What was done.</param>
    /// <param name="entityId">The entity the action applies to.</param>
    /// <param name="metadata">The details of the action, which also give the kind of entity.</param>
    /// <param name="traceId">The trace of the request or job that performed the action, linking it to its logs.</param>
    /// <param name="occurredAt">The current time.</param>
    /// <returns>The new audit event.</returns>
    public static AuditEvent Create<TMetadata>(
        Guid tenantId,
        (AuditActorType Type, Guid? Id) actor,
        AuditAction action,
        Guid entityId,
        TMetadata metadata,
        string? traceId,
        DateTimeOffset occurredAt)
        where TMetadata : IAuditMetadata =>
        new()
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            ActorType = actor.Type,
            ActorId = actor.Id,
            Action = action,
            EntityType = TMetadata.EntityType,
            EntityId = entityId,
            Metadata = JsonSerializer.SerializeToDocument(metadata),
            TraceId = traceId,
            OccurredAt = occurredAt,
        };
}
