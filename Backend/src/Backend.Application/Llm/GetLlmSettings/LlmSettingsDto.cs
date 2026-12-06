namespace Backend.Application.Llm.GetLlmSettings;

/// <summary>The LLM settings of a tenant.</summary>
/// <param name="ProviderKeys">Every supported provider, with the state of its key in the tenant.</param>
/// <param name="DefaultModelId">The catalog id of the default model, or <see langword="null"/> when none is usable.</param>
/// <param name="Models">The models of the catalog whose provider has a key in the tenant: those that can be enabled.</param>
/// <param name="EnabledModelIds">The catalog ids of the enabled models among <paramref name="Models"/>.</param>
/// <param name="CanManageKeys">Whether the caller sets and removes the keys of the providers.</param>
public sealed record LlmSettingsDto(
    IReadOnlyList<LlmProviderKeyDto> ProviderKeys,
    string? DefaultModelId,
    IReadOnlyList<LlmModelDto> Models,
    IReadOnlyList<string> EnabledModelIds,
    bool CanManageKeys);
