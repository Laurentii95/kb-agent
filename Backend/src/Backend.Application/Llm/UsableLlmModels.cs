using Backend.Domain.Llm;

namespace Backend.Application.Llm;

/// <summary>Selects the models of the catalog a tenant can enable and those it can use.</summary>
public static class UsableLlmModels
{
    /// <summary>Selects the models an administrator can enable: those whose provider has a key in the tenant.</summary>
    /// <param name="catalog">The models of the catalog.</param>
    /// <param name="keyProviders">The providers with a key in the tenant.</param>
    /// <returns>The models of the catalog whose provider has a key, in catalog order.</returns>
    public static IReadOnlyList<LlmModelOptions> Enableable(
        IEnumerable<LlmModelOptions> catalog, IReadOnlyCollection<LlmProvider> keyProviders) =>
        WithKey(catalog, keyProviders).ToList();

    /// <summary>Selects the models the tenant can use: enabled, and of a provider with a key.</summary>
    /// <param name="catalog">The models of the catalog.</param>
    /// <param name="keyProviders">The providers with a key in the tenant.</param>
    /// <param name="enabledModelIds">The catalog ids of the models enabled in the tenant.</param>
    /// <returns>The usable models, in catalog order.</returns>
    public static IReadOnlyList<LlmModelOptions> Usable(
        IEnumerable<LlmModelOptions> catalog, IReadOnlyCollection<LlmProvider> keyProviders, IReadOnlyCollection<string> enabledModelIds) =>
        WithKey(catalog, keyProviders).Where(model => enabledModelIds.Contains(model.Id)).ToList();

    private static IEnumerable<LlmModelOptions> WithKey(
        IEnumerable<LlmModelOptions> catalog, IReadOnlyCollection<LlmProvider> keyProviders) =>
        catalog.Where(model => keyProviders.Contains(model.Provider));
}
