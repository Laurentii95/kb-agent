using Backend.Domain.Llm;

namespace Backend.Application.Llm.GetLlmSettings;

/// <summary>A model of the catalog the tenant can use.</summary>
/// <param name="Id">The catalog id of the model.</param>
/// <param name="Provider">The provider that serves the model.</param>
/// <param name="DisplayName">The product name of the model.</param>
/// <param name="Category">What the model is for.</param>
public sealed record LlmModelDto(string Id, LlmProvider Provider, string DisplayName, LlmModelCategory Category);
