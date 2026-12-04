using Backend.Application.Llm;
using Backend.Domain.Llm;
using Microsoft.Extensions.AI;

namespace Backend.Application.Common.Abstractions;

/// <summary>Talks to the LLM providers with the keys of the tenants, in the provider-neutral chat format.</summary>
public interface ILlmClient
{
    /// <summary>Verifies a key with its provider, without consuming tokens.</summary>
    /// <param name="provider">The provider the key belongs to.</param>
    /// <param name="apiKey">The key entered by the owner.</param>
    /// <param name="cancellationToken">Cancels the verification.</param>
    /// <returns>Whether the provider accepted the key, rejected it, or could not be reached.</returns>
    public Task<LlmKeyCheck> CheckKeyAsync(LlmProvider provider, string apiKey, CancellationToken cancellationToken);

    /// <summary>
    /// Sends a conversation to a model of the catalog with the key of the active tenant, on behalf of the current
    /// user, and returns the reply of the model.
    /// </summary>
    /// <param name="modelId">The catalog id of a model whose provider has a key in the active tenant.</param>
    /// <param name="messages">The conversation, in order.</param>
    /// <param name="options">The tools, the output limit (required) and the other settings of the request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The reply of the model, with the tool calls it asks for and the tokens used.</returns>
    public Task<ChatResponse> GetResponseAsync(
        string modelId, IReadOnlyList<ChatMessage> messages, ChatOptions options, CancellationToken cancellationToken);
}
