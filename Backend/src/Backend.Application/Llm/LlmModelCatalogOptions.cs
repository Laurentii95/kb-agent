namespace Backend.Application.Llm;

/// <summary>The models tenants can use, configured by the operator of the installation.</summary>
public sealed class LlmModelCatalogOptions
{
    public const string SectionName = "LlmModels";

    /// <summary>The models of the catalog, each with a unique identifier.</summary>
    public IReadOnlyList<LlmModelOptions> Models { get; init; } = [];
}
