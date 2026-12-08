using Backend.Domain.Audit;

namespace Backend.Application.Audit;

/// <summary>An event of the audit trail, as the owners and the administrators of the tenant see it.</summary>
/// <param name="Id">The identifier of the event.</param>
/// <param name="ActorType">Who performed the action.</param>
/// <param name="ActorEmail">The email address of the user who performed the action; <see langword="null"/> when the actor is not a user or their account no longer exists.</param>
/// <param name="Action">What was done.</param>
/// <param name="EntityType">The kind of entity the action applies to.</param>
/// <param name="EntityId">The entity the action applies to.</param>
/// <param name="OccurredAt">When the action was performed.</param>
public sealed record AuditEventDto(
    Guid Id,
    AuditActorType ActorType,
    string? ActorEmail,
    AuditAction Action,
    AuditEntityType EntityType,
    Guid EntityId,
    DateTimeOffset OccurredAt)
{
    /// <summary>Creates the DTO of an event of the audit trail.</summary>
    /// <param name="entry">The event.</param>
    /// <returns>The DTO.</returns>
    public static AuditEventDto From(AuditTrailEntry entry) =>
        new(entry.Id, entry.ActorType, entry.ActorEmail, entry.Action, entry.EntityType, entry.EntityId, entry.OccurredAt);
}
