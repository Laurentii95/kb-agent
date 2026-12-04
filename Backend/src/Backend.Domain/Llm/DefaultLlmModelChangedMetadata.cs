using Backend.Domain.Audit;

namespace Backend.Domain.Llm;

/// <summary>The details of a default model changed event: the entity id identifies the tenant, and nothing else is recorded.</summary>
public sealed record DefaultLlmModelChangedMetadata : IAuditMetadata
{
    public static AuditEntityType EntityType => AuditEntityType.Tenant;
}
