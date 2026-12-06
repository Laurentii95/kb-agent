using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Backend.Application.Llm.UpdateLlmSettings;

/// <summary>
/// Saves the enabled models and the default model of the active tenant together: the enabled models must belong to
/// providers with a key, and the enabled models of providers without a key stay stored; only the owners and the
/// administrators of the tenant change them.
/// </summary>
public sealed class UpdateLlmSettingsHandler : IRequestHandler<UpdateLlmSettingsCommand, Result>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    private readonly IAuditLog _auditLog;

    private readonly LlmModelCatalogOptions _catalog;

    public UpdateLlmSettingsHandler(
        ICurrentUser currentUser, IAppDbContext dbContext, IAuditLog auditLog, IOptions<LlmModelCatalogOptions> catalog)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
        _auditLog = auditLog;
        _catalog = catalog.Value;
    }

    public async Task<Result> Handle(UpdateLlmSettingsCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { TenantId: not null, TenantRole: { } role })
        {
            return AccountErrors.SessionInvalid;
        }

        if (!LlmRules.ManagesSettings(role))
        {
            return LlmErrors.SettingsForbidden;
        }

        var keyProviders = await _dbContext.TenantLlmKeys.Select(key => key.Provider).ToListAsync(cancellationToken);
        var enableable = UsableLlmModels.Enableable(_catalog.Models, keyProviders).Select(model => model.Id).ToHashSet();
        if (!request.EnabledModelIds.All(enableable.Contains))
        {
            return LlmErrors.ModelUnavailable(nameof(UpdateLlmSettingsCommand.EnabledModelIds));
        }

        var tenant = await _dbContext.Tenants.SingleAsync(cancellationToken);
        var enabled = tenant.EnabledLlmModelIds.Where(modelId => !enableable.Contains(modelId))
            .Concat(request.EnabledModelIds)
            .ToHashSet();
        if (RecordChanges(tenant, enabled, request.DefaultModelId))
        {
            tenant.ChangeLlmModels(enabled, request.DefaultModelId);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }

    private bool RecordChanges(Tenant tenant, HashSet<string> enabled, string? defaultModelId)
    {
        var enabledChanged = !enabled.SetEquals(tenant.EnabledLlmModelIds);
        if (enabledChanged)
        {
            _auditLog.Record(AuditAction.EnabledLlmModelsChanged, tenant.Id, new EnabledLlmModelsChangedMetadata());
        }

        var defaultChanged = tenant.DefaultLlmModelId != defaultModelId;
        if (defaultChanged)
        {
            _auditLog.Record(AuditAction.DefaultLlmModelChanged, tenant.Id, new DefaultLlmModelChangedMetadata());
        }

        return enabledChanged || defaultChanged;
    }
}
