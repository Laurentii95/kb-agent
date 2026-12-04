using Backend.Application.Common.Abstractions;
using Backend.Application.Llm;
using Backend.Domain.Llm;
using Microsoft.Extensions.AI;

namespace Backend.Testing;

/// <summary>Verifies provider keys with a scripted outcome, without calling any provider.</summary>
public sealed class FakeLlmClient : ILlmClient
{
    /// <summary>The outcome of every key verification.</summary>
    public LlmKeyCheck KeyCheck { get; set; } = LlmKeyCheck.Valid;

    /// <summary>The keys verified so far, with their provider, oldest first.</summary>
    public List<(LlmProvider Provider, string ApiKey)> CheckedKeys { get; } = [];

    public Task<LlmKeyCheck> CheckKeyAsync(LlmProvider provider, string apiKey, CancellationToken cancellationToken)
    {
        CheckedKeys.Add((provider, apiKey));
        return Task.FromResult(KeyCheck);
    }

    public Task<ChatResponse> GetResponseAsync(
        string modelId, IReadOnlyList<ChatMessage> messages, ChatOptions options, CancellationToken cancellationToken) =>
        throw new NotSupportedException("The fake LLM client has no scripted replies.");
}
