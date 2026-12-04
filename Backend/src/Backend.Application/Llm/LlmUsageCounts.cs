namespace Backend.Application.Llm;

/// <summary>The keys of the additional token counts every LLM client reports with the usage of a reply.</summary>
public static class LlmUsageCounts
{
    /// <summary>The input tokens written to the prompt cache of the provider, also counted in the input tokens.</summary>
    public const string CacheWriteInputTokens = "cache_write_input_tokens";
}
