namespace Backend.Domain.Audit;

/// <summary>The details of an audited action: identifiers, enum values and numbers only, never personal data or content.</summary>
public interface IAuditMetadata
{
    /// <summary>The kind of entity the action applies to.</summary>
    public static abstract AuditEntityType EntityType { get; }
}
