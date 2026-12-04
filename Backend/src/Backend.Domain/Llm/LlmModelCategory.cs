namespace Backend.Domain.Llm;

/// <summary>The categories of the models of the catalog, from the fastest and cheapest to the most capable.</summary>
public enum LlmModelCategory : short
{
    Fast = 1,
    Balanced = 2,
    Advanced = 3,
}
