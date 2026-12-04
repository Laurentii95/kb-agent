using Backend.Domain.Audit;

namespace Backend.Domain.Llm;

/// <summary>The details of a provider key removed event: the provider, never the key.</summary>
/// <param name="Provider">The provider of the key.</param>
public sealed record LlmProviderKeyRemovedMetadata(LlmProvider Provider) : IAuditMetadata
{
    public static AuditEntityType EntityType => AuditEntityType.LlmProviderKey;
}
