using Backend.Application.Common.Abstractions;
using Backend.Application.Llm;
using Backend.Domain.Llm;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace Backend.Infrastructure.Llm;

/// <summary>Sends each request to the client of the provider of the model, with the key of the active tenant.</summary>
public sealed class LlmClient : ILlmClient
{
    private readonly IReadOnlyList<ILlmProviderClient> _providerClients;

    private readonly LlmModelCatalogOptions _catalog;

    private readonly IAppDbContext _dbContext;

    private readonly LlmKeyProtector _keyProtector;

    private readonly ICurrentUser _currentUser;

    public LlmClient(
        IEnumerable<ILlmProviderClient> providerClients,
        IOptions<LlmModelCatalogOptions> catalog,
        IAppDbContext dbContext,
        LlmKeyProtector keyProtector,
        ICurrentUser currentUser)
    {
        _providerClients = providerClients.ToList();
        _catalog = catalog.Value;
        _dbContext = dbContext;
        _keyProtector = keyProtector;
        _currentUser = currentUser;
    }

    public Task<LlmKeyCheck> CheckKeyAsync(LlmProvider provider, string apiKey, CancellationToken cancellationToken) =>
        ProviderClient(provider).CheckKeyAsync(apiKey, cancellationToken);

    public async Task<ChatResponse> GetResponseAsync(
        string modelId, IReadOnlyList<ChatMessage> messages, ChatOptions options, CancellationToken cancellationToken)
    {
        var model = _catalog.Models.FirstOrDefault(model => model.Id == modelId)
            ?? throw new ArgumentException($"The model {modelId} is not in the catalog.", nameof(modelId));
        var providerClient = ProviderClient(model.Provider);
        var maxOutputTokens = options.MaxOutputTokens
            ?? throw new ArgumentException("The options carry the output limit of the request.", nameof(options));
        var userId = _currentUser.UserId
            ?? throw new InvalidOperationException("Models are called only on behalf of a user.");
        var key = await _dbContext.TenantLlmKeys.AsNoTracking()
            .FirstOrDefaultAsync(key => key.Provider == model.Provider, cancellationToken)
            ?? throw new InvalidOperationException("The active tenant has no key of the provider of the model.");

        var request = new LlmProviderRequest(_keyProtector.Unprotect(key.ProtectedKey), model.ModelId, maxOutputTokens, userId);
        return await providerClient.GetResponseAsync(request, messages, options, cancellationToken);
    }

    private ILlmProviderClient ProviderClient(LlmProvider provider) =>
        _providerClients.FirstOrDefault(client => client.Provider == provider)
        ?? throw new ArgumentOutOfRangeException(nameof(provider), provider, "The provider has no client.");
}
