using Anthropic;
using Anthropic.Core;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;
using Anthropic.Models.Models;
using Backend.Application.Common.Abstractions;
using Backend.Application.Llm;
using Backend.Domain.Llm;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace Backend.Infrastructure.Llm;

/// <summary>Talks to the Anthropic API with the keys of the tenants, through the official Anthropic SDK.</summary>
public sealed class AnthropicLlmClient : ILlmClient
{
    /// <summary>The name of the HTTP client of the Anthropic API.</summary>
    public const string HttpClientName = "Anthropic";

    private const int ModelsCheckedPerKey = 1;

    private readonly IHttpClientFactory _httpClientFactory;

    private readonly AnthropicOptions _options;

    private readonly LlmModelCatalogOptions _catalog;

    private readonly IAppDbContext _dbContext;

    private readonly LlmKeyProtector _keyProtector;

    private readonly ICurrentUser _currentUser;

    public AnthropicLlmClient(
        IHttpClientFactory httpClientFactory,
        IOptions<AnthropicOptions> options,
        IOptions<LlmModelCatalogOptions> catalog,
        IAppDbContext dbContext,
        LlmKeyProtector keyProtector,
        ICurrentUser currentUser)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _catalog = catalog.Value;
        _dbContext = dbContext;
        _keyProtector = keyProtector;
        _currentUser = currentUser;
    }

    public async Task<LlmKeyCheck> CheckKeyAsync(LlmProvider provider, string apiKey, CancellationToken cancellationToken)
    {
        EnsureAnthropic(provider);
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
        string modelId, IReadOnlyList<ChatMessage> messages, ChatOptions options, CancellationToken cancellationToken)
    {
        var model = _catalog.Models.FirstOrDefault(model => model.Id == modelId)
            ?? throw new ArgumentException($"The model {modelId} is not in the catalog.", nameof(modelId));
        EnsureAnthropic(model.Provider);
        var maxOutputTokens = options.MaxOutputTokens
            ?? throw new ArgumentException("The options carry the output limit of the request.", nameof(options));
        var userId = _currentUser.UserId
            ?? throw new InvalidOperationException("Models are called only on behalf of a user.");
        var key = await _dbContext.TenantLlmKeys.AsNoTracking()
            .FirstOrDefaultAsync(key => key.Provider == model.Provider, cancellationToken)
            ?? throw new InvalidOperationException("The active tenant has no key of the provider of the model.");

        using var client = CreateClient(_keyProtector.Unprotect(key.ProtectedKey));
        using var chatClient = client.AsIChatClient(model.ModelId);
        var requestOptions = options.Clone();
        requestOptions.RawRepresentationFactory = _ => EndUserParams(model.ModelId, maxOutputTokens, userId);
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

    private static MessageCreateParams EndUserParams(string providerModelId, int maxOutputTokens, Guid userId) =>
        new()
        {
            Model = providerModelId,
            MaxTokens = maxOutputTokens,
            Messages = [],
            Metadata = new Metadata { UserID = userId.ToString() },
        };

    private static bool IsUnavailable(Exception exception, CancellationToken cancellationToken) =>
        exception is AnthropicException or HttpRequestException
        || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested);

    private static void EnsureAnthropic(LlmProvider provider)
    {
        if (provider is not LlmProvider.Anthropic)
        {
            throw new ArgumentOutOfRangeException(nameof(provider), provider, "The provider has no client.");
        }
    }
}
