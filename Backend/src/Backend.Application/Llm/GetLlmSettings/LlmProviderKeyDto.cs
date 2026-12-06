using Backend.Domain.Llm;

namespace Backend.Application.Llm.GetLlmSettings;

/// <summary>The state of the key of a provider in a tenant, without the key itself.</summary>
/// <param name="Provider">The provider.</param>
/// <param name="KeySuffix">The last characters of the key, or <see langword="null"/> when the tenant has no key.</param>
/// <param name="UpdatedAt">When the key was last set, or <see langword="null"/> when the tenant has no key.</param>
/// <param name="PaidTierRequired">Whether a key of the provider is saved only once the owner confirms it belongs to a paid project.</param>
public sealed record LlmProviderKeyDto(LlmProvider Provider, string? KeySuffix, DateTimeOffset? UpdatedAt, bool PaidTierRequired);
