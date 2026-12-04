using Backend.Domain.Audit;

namespace Backend.Domain.Llm;

/// <summary>The details of a provider key set or replaced event: the provider, never the key.</summary>
/// <param name="Provider">The provider of the key.</param>
public sealed record LlmProviderKeySetMetadata(LlmProvider Provider) : IAuditMetadata
{
    public static AuditEntityType EntityType => AuditEntityType.LlmProviderKey;
}
