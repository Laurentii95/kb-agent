using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Backend.Application.Llm.GetLlmSettings;

/// <summary>
/// Returns the LLM settings of the active tenant to its owners and administrators: every provider with the last
/// characters of its key, the models of the providers with a key, those of them enabled, the default model when it is
/// usable, and whether the caller manages the keys.
/// </summary>
public sealed class GetLlmSettingsHandler : IRequestHandler<GetLlmSettingsQuery, Result<LlmSettingsDto>>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    private readonly LlmModelCatalogOptions _catalog;

    public GetLlmSettingsHandler(ICurrentUser currentUser, IAppDbContext dbContext, IOptions<LlmModelCatalogOptions> catalog)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
        _catalog = catalog.Value;
    }

    public async Task<Result<LlmSettingsDto>> Handle(GetLlmSettingsQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { TenantId: not null, TenantRole: { } role })
        {
            return AccountErrors.SessionInvalid;
        }

        if (!LlmRules.ManagesSettings(role))
        {
            return LlmErrors.SettingsForbidden;
        }

        var keys = await _dbContext.TenantLlmKeys.AsNoTracking().ToListAsync(cancellationToken);
        var tenant = await _dbContext.Tenants.AsNoTracking().SingleAsync(cancellationToken);
        var keyProviders = keys.Select(key => key.Provider).ToList();
        var enabledModelIds = UsableLlmModels.Usable(_catalog.Models, keyProviders, tenant.EnabledLlmModelIds)
            .Select(model => model.Id)
            .ToList();

        return new LlmSettingsDto(
            Enum.GetValues<LlmProvider>().Select(provider => ProviderKey(provider, keys)).ToList(),
            tenant.DefaultLlmModelId is { } defaultModelId && enabledModelIds.Contains(defaultModelId) ? defaultModelId : null,
            UsableLlmModels.Enableable(_catalog.Models, keyProviders)
                .Select(model => new LlmModelDto(model.Id, model.Provider, model.DisplayName, model.Category))
                .ToList(),
            enabledModelIds,
            role is TenantRole.Owner);
    }

    private static LlmProviderKeyDto ProviderKey(LlmProvider provider, List<TenantLlmKey> keys) =>
        keys.FirstOrDefault(key => key.Provider == provider) is { } key
            ? new LlmProviderKeyDto(provider, key.KeySuffix, key.UpdatedAt, LlmRules.RequiresPaidTier(provider))
            : new LlmProviderKeyDto(provider, KeySuffix: null, UpdatedAt: null, LlmRules.RequiresPaidTier(provider));
}
