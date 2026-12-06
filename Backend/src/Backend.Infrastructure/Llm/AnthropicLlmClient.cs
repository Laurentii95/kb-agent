using Anthropic;
using Anthropic.Core;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;
using Anthropic.Models.Models;
using Backend.Application.Llm;
using Backend.Domain.Llm;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace Backend.Infrastructure.Llm;

/// <summary>Talks to the Anthropic API, through the official Anthropic SDK.</summary>
public sealed class AnthropicLlmClient : ILlmProviderClient
{
    /// <summary>The name of the HTTP client of the Anthropic API.</summary>
    public const string HttpClientName = "Anthropic";

    private const int ModelsCheckedPerKey = 1;

    private readonly IHttpClientFactory _httpClientFactory;

    private readonly AnthropicOptions _options;

    public AnthropicLlmClient(IHttpClientFactory httpClientFactory, IOptions<AnthropicOptions> options)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
    }

    public LlmProvider Provider => LlmProvider.Anthropic;

    public async Task<LlmKeyCheck> CheckKeyAsync(string apiKey, CancellationToken cancellationToken)
    {
        using var client = CreateClient(apiKey);
        try
        {
            await client.Models.List(new ModelListParams { Limit = ModelsCheckedPerKey }, cancellationToken);
            return LlmKeyCheck.Valid;
        }
        catch (Exception exception) when (exception is AnthropicUnauthorizedException or AnthropicForbiddenException)
        {
            return LlmKeyCheck.Rejected;
        }
        catch (Exception exception) when (IsUnavailable(exception, cancellationToken))
        {
            return LlmKeyCheck.Unavailable;
        }
    }

    public async Task<ChatResponse> GetResponseAsync(
        LlmProviderRequest request, IReadOnlyList<ChatMessage> messages, ChatOptions options, CancellationToken cancellationToken)
    {
        using var client = CreateClient(request.ApiKey);
        using var chatClient = client.AsIChatClient(request.ModelId);
        var requestOptions = options.Clone();
        requestOptions.RawRepresentationFactory = _ => EndUserParams(request);
        var response = await chatClient.GetResponseAsync(messages, requestOptions, cancellationToken);
        AddCacheWriteCount(response);
        return response;
    }

    private AnthropicClient CreateClient(string apiKey) =>
        new(new ClientOptions
        {
            ApiKey = apiKey,
            BaseUrl = _options.BaseUrl,
            HttpClient = _httpClientFactory.CreateClient(HttpClientName),
            MaxRetries = _options.MaxRetries,
            Timeout = _options.Timeout,
        });

    private static void AddCacheWriteCount(ChatResponse response)
    {
        if (response is not { Usage: { } usage, RawRepresentation: Message message })
        {
            return;
        }

        usage.AdditionalCounts ??= [];
        usage.AdditionalCounts[LlmUsageCounts.CacheWriteInputTokens] = message.Usage.CacheCreationInputTokens ?? 0;
    }

    private static MessageCreateParams EndUserParams(LlmProviderRequest request) =>
        new()
        {
            Model = request.ModelId,
            MaxTokens = request.MaxOutputTokens,
            Messages = [],
            Metadata = new Metadata { UserID = request.UserId.ToString() },
        };

    private static bool IsUnavailable(Exception exception, CancellationToken cancellationToken) =>
        exception is AnthropicException or HttpRequestException
        || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested);
}
