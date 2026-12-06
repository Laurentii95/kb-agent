using Backend.Application.Llm;
using Backend.Domain.Llm;
using Microsoft.Extensions.AI;

namespace Backend.Infrastructure.Llm;

/// <summary>Talks to the API of one LLM provider, with a key in clear given by the caller.</summary>
public interface ILlmProviderClient
{
    /// <summary>The provider this client talks to.</summary>
    public LlmProvider Provider { get; }

    /// <summary>Verifies a key with the provider, without consuming tokens.</summary>
    /// <param name="apiKey">The key entered by the owner.</param>
    /// <param name="cancellationToken">Cancels the verification.</param>
    /// <returns>Whether the provider accepted the key, rejected it, or could not be reached.</returns>
    public Task<LlmKeyCheck> CheckKeyAsync(string apiKey, CancellationToken cancellationToken);

    /// <summary>Sends a conversation to a model of the provider and returns the reply of the model.</summary>
    /// <param name="request">The key, the model, the output limit and the user the request is sent for.</param>
    /// <param name="messages">The conversation, in order.</param>
    /// <param name="options">The tools and the other settings of the request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The reply of the model, with the tool calls it asks for and the tokens used.</returns>
    public Task<ChatResponse> GetResponseAsync(
        LlmProviderRequest request, IReadOnlyList<ChatMessage> messages, ChatOptions options, CancellationToken cancellationToken);
}
