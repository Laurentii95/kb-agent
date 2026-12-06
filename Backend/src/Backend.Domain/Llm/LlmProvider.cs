namespace Backend.Domain.Llm;

/// <summary>The LLM providers a tenant can use with its own API key.</summary>
public enum LlmProvider : short
{
    Anthropic = 1,
    OpenAI = 2,
    Gemini = 3,
}
