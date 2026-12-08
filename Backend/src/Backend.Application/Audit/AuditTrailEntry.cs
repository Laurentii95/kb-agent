using Backend.Domain.Audit;

namespace Backend.Application.Audit;

/// <summary>An event of the audit trail of the active tenant, with the email address of the user who performed it.</summary>
public sealed record AuditTrailEntry
{
    /// <summary>The identifier of the event.</summary>
    public required Guid Id { get; init; }

    /// <summary>Who performed the action.</summary>
    public required AuditActorType ActorType { get; init; }

    /// <summary>The identifier of the actor, when they have one.</summary>
    public required Guid? ActorId { get; init; }

    /// <summary>The email address of the user who performed the action; <see langword="null"/> when the actor is not a user or their account no longer exists.</summary>
    public required string? ActorEmail { get; init; }

    /// <summary>What was done.</summary>
    public required AuditAction Action { get; init; }

    /// <summary>The kind of entity the action applies to.</summary>
    public required AuditEntityType EntityType { get; init; }

    /// <summary>The entity the action applies to.</summary>
    public required Guid EntityId { get; init; }

    /// <summary>When the action was performed.</summary>
    public required DateTimeOffset OccurredAt { get; init; }
}
