using System.Text.Json;
using Backend.Application.Common.Abstractions;
using Backend.Application.Llm;
using Backend.Domain.Llm;
using Microsoft.Extensions.AI;

namespace Backend.Testing;

/// <summary>Verifies provider keys and answers conversations with scripted outcomes, without calling any provider.</summary>
public sealed class FakeLlmClient : ILlmClient
{
    /// <summary>The outcome of every key verification.</summary>
    public LlmKeyCheck KeyCheck { get; set; } = LlmKeyCheck.Valid;

    /// <summary>The keys verified so far, with their provider, oldest first.</summary>
    public List<(LlmProvider Provider, string ApiKey)> CheckedKeys { get; } = [];

    /// <summary>The replies of the model, one per call in order; each one receives the conversation sent.</summary>
    public Queue<Func<IReadOnlyList<ChatMessage>, ChatResponse>> Replies { get; } = new();

    /// <summary>The conversations sent so far, oldest first, as they were when sent.</summary>
    public List<(string ModelId, IReadOnlyList<ChatMessage> Messages, ChatOptions Options)> Requests { get; } = [];

    public Task<LlmKeyCheck> CheckKeyAsync(LlmProvider provider, string apiKey, CancellationToken cancellationToken)
    {
        CheckedKeys.Add((provider, apiKey));
        return Task.FromResult(KeyCheck);
    }

    public Task<ChatResponse> GetResponseAsync(
        string modelId, IReadOnlyList<ChatMessage> messages, ChatOptions options, CancellationToken cancellationToken)
    {
        Requests.Add((modelId, messages.ToList(), options));
        if (!Replies.TryDequeue(out var reply))
        {
            throw new InvalidOperationException("The fake LLM client has no scripted reply left.");
        }

        return Task.FromResult(reply(messages));
    }

    /// <summary>Creates a reply that calls a tool.</summary>
    /// <param name="toolName">The name of the tool.</param>
    /// <param name="arguments">The arguments of the call, as JSON.</param>
    /// <param name="usage">The tokens the reply reports; none when not given.</param>
    /// <returns>The reply.</returns>
    public static ChatResponse ToolCall(string toolName, string arguments, UsageDetails? usage = null)
    {
        var values = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(arguments) ?? [];
        var call = new FunctionCallContent(
            $"call-{Guid.CreateVersion7():N}", toolName, values.ToDictionary(value => value.Key, value => (object?)value.Value));
        return new ChatResponse(new ChatMessage(ChatRole.Assistant, [call])) { Usage = usage };
    }

    /// <summary>Creates a reply that answers with a text.</summary>
    /// <param name="text">The answer.</param>
    /// <param name="usage">The tokens the reply reports; none when not given.</param>
    /// <returns>The reply.</returns>
    public static ChatResponse Text(string text, UsageDetails? usage = null) =>
        new(new ChatMessage(ChatRole.Assistant, text)) { Usage = usage };

    /// <summary>Reads the results of the tools in a conversation.</summary>
    /// <param name="messages">The conversation.</param>
    /// <returns>The result of every tool call, in order, as sent to the model.</returns>
    public static IReadOnlyList<string> ToolResults(IReadOnlyList<ChatMessage> messages) =>
        messages.SelectMany(message => message.Contents).OfType<FunctionResultContent>()
            .Select(result => result.Result?.ToString() ?? string.Empty)
            .ToList();
}
