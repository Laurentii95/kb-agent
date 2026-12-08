using Backend.Domain.Llm;

namespace Backend.Application.Llm.SearchLlmModels;

/// <summary>A model the user can use in the chat.</summary>
/// <param name="Id">The catalog id of the model.</param>
/// <param name="Provider">The provider that serves the model.</param>
/// <param name="DisplayName">The product name of the model.</param>
/// <param name="Category">What the model is for.</param>
/// <param name="IsDefault">Whether it is the default model of the tenant, which new conversations start with.</param>
public sealed record UsableLlmModelDto(string Id, LlmProvider Provider, string DisplayName, LlmModelCategory Category, bool IsDefault);
