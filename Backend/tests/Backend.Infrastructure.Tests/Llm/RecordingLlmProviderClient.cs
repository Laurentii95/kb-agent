using Backend.Application.Llm;
using Backend.Domain.Llm;
using Backend.Infrastructure.Llm;
using Microsoft.Extensions.AI;

namespace Backend.Infrastructure.Tests.Llm;

/// <summary>A provider client that records what it receives and answers with fixed outcomes.</summary>
public sealed class RecordingLlmProviderClient : ILlmProviderClient
{
    /// <summary>The reply returned to every conversation.</summary>
    public static readonly ChatResponse Reply = new(new ChatMessage(ChatRole.Assistant, "Hello"));

    public RecordingLlmProviderClient(LlmProvider provider)
    {
        Provider = provider;
    }

    public LlmProvider Provider { get; }

    /// <summary>The keys verified so far, oldest first.</summary>
    public List<string> CheckedKeys { get; } = [];

    /// <summary>The requests sent so far, oldest first.</summary>
    public List<LlmProviderRequest> Requests { get; } = [];

    public Task<LlmKeyCheck> CheckKeyAsync(string apiKey, CancellationToken cancellationToken)
    {
        CheckedKeys.Add(apiKey);
        return Task.FromResult(LlmKeyCheck.Valid);
    }

    public Task<ChatResponse> GetResponseAsync(
        LlmProviderRequest request, IReadOnlyList<ChatMessage> messages, ChatOptions options, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        return Task.FromResult(Reply);
    }
}
