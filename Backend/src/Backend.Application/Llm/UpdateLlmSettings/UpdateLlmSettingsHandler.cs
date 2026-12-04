using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Domain.Llm;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Backend.Application.Llm.UpdateLlmSettings;

/// <summary>
/// Saves the default model of the active tenant, which must be a model of the catalog whose provider has a key in the
/// tenant; only the owners and the administrators of the tenant change it.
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

        if (request.DefaultModelId is { } modelId && !await IsUsableAsync(modelId, cancellationToken))
        {
            return LlmErrors.ModelUnavailable(nameof(UpdateLlmSettingsCommand.DefaultModelId));
        }

        var tenant = await _dbContext.Tenants.SingleAsync(cancellationToken);
        if (tenant.DefaultLlmModelId != request.DefaultModelId)
        {
            tenant.ChangeDefaultLlmModel(request.DefaultModelId);
            _auditLog.Record(AuditAction.DefaultLlmModelChanged, tenant.Id, new DefaultLlmModelChangedMetadata());
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }

    private async Task<bool> IsUsableAsync(string modelId, CancellationToken cancellationToken) =>
        _catalog.Models.FirstOrDefault(model => model.Id == modelId) is { } model
        && await _dbContext.TenantLlmKeys.AnyAsync(key => key.Provider == model.Provider, cancellationToken);
}
