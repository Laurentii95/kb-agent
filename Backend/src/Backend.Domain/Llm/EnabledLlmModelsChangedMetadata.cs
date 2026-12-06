using Backend.Domain.Audit;

namespace Backend.Domain.Llm;

/// <summary>The details of an enabled models changed event: the entity id identifies the tenant, and nothing else is recorded.</summary>
public sealed record EnabledLlmModelsChangedMetadata : IAuditMetadata
{
    public static AuditEntityType EntityType => AuditEntityType.Tenant;
}
