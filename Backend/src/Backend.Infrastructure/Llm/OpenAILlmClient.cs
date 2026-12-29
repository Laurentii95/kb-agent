using System.ClientModel;
using System.ClientModel.Primitives;
using System.Net;
using Backend.Application.Llm;
using Backend.Domain.Llm;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using OpenAI;
using OpenAI.Responses;

// The Responses API is used despite being experimental in the SDK, because Chat Completions does not support tools with reasoning.
#pragma warning disable OPENAI001

namespace Backend.Infrastructure.Llm;

/// <summary>Talks to the Responses API of OpenAI, through the official OpenAI SDK, without storing the replies.</summary>
public sealed class OpenAILlmClient : ILlmProviderClient
{
    /// <summary>The name of the HTTP client of the OpenAI API.</summary>
    public const string HttpClientName = "OpenAI";

    private readonly IHttpClientFactory _httpClientFactory;

    private readonly OpenAIOptions _options;

    public OpenAILlmClient(IHttpClientFactory httpClientFactory, IOptions<OpenAIOptions> options)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
    }

    public LlmProvider Provider => LlmProvider.OpenAI;

    public async Task<LlmKeyCheck> CheckKeyAsync(string apiKey, CancellationToken cancellationToken)
    {
        try
        {
            await CreateClient(apiKey).GetOpenAIModelClient().GetModelsAsync(cancellationToken);
            return LlmKeyCheck.Valid;
        }
        catch (ClientResultException exception)
            when (exception.Status is (int)HttpStatusCode.Unauthorized or (int)HttpStatusCode.Forbidden)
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
        using var chatClient = CreateClient(request.ApiKey).GetResponsesClient().AsIChatClient(request.ModelId);
        var requestOptions = options.Clone();
        requestOptions.RawRepresentationFactory = _ => EndUserOptions(request);
        var response = await chatClient.GetResponseAsync(messages, requestOptions, cancellationToken);
        AddCacheWriteCount(response);
        return response;
    }

    private OpenAIClient CreateClient(string apiKey) =>
        new(new ApiKeyCredential(apiKey), new OpenAIClientOptions
        {
            Endpoint = new Uri(_options.BaseUrl),
            Transport = new HttpClientPipelineTransport(_httpClientFactory.CreateClient(HttpClientName)),
            RetryPolicy = new ClientRetryPolicy(_options.MaxRetries),
            NetworkTimeout = _options.Timeout,
        });

    private static void AddCacheWriteCount(ChatResponse response)
    {
        if (response is not { Usage: { } usage, RawRepresentation: ResponseResult result })
        {
            return;
        }

        usage.AdditionalCounts ??= [];
        usage.AdditionalCounts[LlmUsageCounts.CacheWriteInputTokens] = result.Usage?.InputTokenDetails?.CacheWriteTokenCount ?? 0;
    }

    private static CreateResponseOptions EndUserOptions(LlmProviderRequest request) =>
        new()
        {
            MaxOutputTokenCount = request.MaxOutputTokens,
            // SafetyIdentifier is used despite being experimental, because it is the end-user identifier OpenAI recommends over the deprecated user field.
            SafetyIdentifier = request.UserId.ToString(),
            StoredOutputEnabled = false,
            IncludedProperties = { IncludedResponseProperty.ReasoningEncryptedContent },
        };

    private static bool IsUnavailable(Exception exception, CancellationToken cancellationToken) =>
        exception is ClientResultException or HttpRequestException
        || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested);
}
