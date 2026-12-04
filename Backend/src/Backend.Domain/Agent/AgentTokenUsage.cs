namespace Backend.Domain.Agent;

/// <summary>The tokens a call to a model consumed, as reported by its provider.</summary>
/// <param name="InputTokens">The tokens of the input, those written to and read from the prompt cache included.</param>
/// <param name="OutputTokens">The tokens of the output.</param>
/// <param name="CacheWriteTokens">The input tokens written to the prompt cache.</param>
/// <param name="CacheReadTokens">The input tokens read from the prompt cache.</param>
public sealed record AgentTokenUsage(long InputTokens, long OutputTokens, long CacheWriteTokens, long CacheReadTokens);
