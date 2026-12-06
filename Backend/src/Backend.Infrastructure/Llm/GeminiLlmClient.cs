using System.Net;
using Backend.Application.Llm;
using Backend.Domain.Llm;
using Google.GenAI;
using Google.GenAI.Types;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace Backend.Infrastructure.Llm;

/// <summary>Talks to the Gemini API, through the official Google Gen AI SDK.</summary>
public sealed class GeminiLlmClient : ILlmProviderClient
{
    /// <summary>The name of the HTTP client of the Gemini API.</summary>
    public const string HttpClientName = "Gemini";

    private const int ModelsCheckedPerKey = 1;

    private readonly IHttpClientFactory _httpClientFactory;

    private readonly GeminiOptions _options;

    public GeminiLlmClient(IHttpClientFactory httpClientFactory, IOptions<GeminiOptions> options)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
    }

    public LlmProvider Provider => LlmProvider.Gemini;

    public async Task<LlmKeyCheck> CheckKeyAsync(string apiKey, CancellationToken cancellationToken)
    {
        using var client = CreateClient(apiKey);
        try
        {
            await client.Models.ListAsync(new ListModelsConfig { PageSize = ModelsCheckedPerKey }, cancellationToken);
            return LlmKeyCheck.Valid;
        }
        catch (ClientError exception) when (IsRejected(exception))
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
        requestOptions.RawRepresentationFactory = _ => SingleRequestConfig(request);
        var response = await chatClient.GetResponseAsync(messages, requestOptions, cancellationToken);
        AddCacheWriteCount(response);
        return response;
    }

    private Client CreateClient(string apiKey) =>
        new(
            enterprise: false,
            vertexAI: false,
            apiKey: apiKey,
            httpOptions: new HttpOptions
            {
                BaseUrl = _options.BaseUrl,
                ApiVersion = _options.ApiVersion,
                Timeout = (int)_options.Timeout.TotalMilliseconds,
                RetryOptions = new HttpRetryOptions { Attempts = _options.MaxRetries + 1 },
            },
            clientOptions: new ClientOptions { HttpClientFactory = () => _httpClientFactory.CreateClient(HttpClientName) });

    private static void AddCacheWriteCount(ChatResponse response)
    {
        if (response.Usage is not { } usage)
        {
            return;
        }

        usage.AdditionalCounts ??= [];
        usage.AdditionalCounts[LlmUsageCounts.CacheWriteInputTokens] = 0;
    }

    private static GenerateContentConfig SingleRequestConfig(LlmProviderRequest request) =>
        new()
        {
            MaxOutputTokens = request.MaxOutputTokens,
            AutomaticContinuation = false,
        };

    private static bool IsRejected(ClientError exception) =>
        exception.StatusCode is (int)HttpStatusCode.BadRequest or (int)HttpStatusCode.Unauthorized or (int)HttpStatusCode.Forbidden;

    private static bool IsUnavailable(Exception exception, CancellationToken cancellationToken) =>
        exception is HttpRequestException
        || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested);
}
