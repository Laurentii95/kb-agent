using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Backend.Application.Llm.RemoveLlmProviderKey;

/// <summary>
/// Deletes the key of a provider and, when the default model of the tenant belongs to that provider, unsets it, since
/// it can no longer be used; only the owners of the tenant remove keys.
/// </summary>
public sealed class RemoveLlmProviderKeyHandler : IRequestHandler<RemoveLlmProviderKeyCommand, Result>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    private readonly IAuditLog _auditLog;

    private readonly LlmModelCatalogOptions _catalog;

    public RemoveLlmProviderKeyHandler(
        ICurrentUser currentUser, IAppDbContext dbContext, IAuditLog auditLog, IOptions<LlmModelCatalogOptions> catalog)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
        _auditLog = auditLog;
        _catalog = catalog.Value;
    }

    public async Task<Result> Handle(RemoveLlmProviderKeyCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { TenantId: not null, TenantRole: { } role })
        {
            return AccountErrors.SessionInvalid;
        }

        if (role is not TenantRole.Owner)
        {
            return LlmErrors.KeysForbidden;
        }

        var key = await _dbContext.TenantLlmKeys.FirstOrDefaultAsync(key => key.Provider == request.Provider, cancellationToken);
        if (key is null)
        {
            return LlmErrors.KeyNotFound;
        }

        _dbContext.TenantLlmKeys.Remove(key);
        _auditLog.Record(AuditAction.LlmProviderKeyRemoved, key.Id, new LlmProviderKeyRemovedMetadata(request.Provider));
        await UnsetDefaultModelOfAsync(request.Provider, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private async Task UnsetDefaultModelOfAsync(LlmProvider provider, CancellationToken cancellationToken)
    {
        var tenant = await _dbContext.Tenants.SingleAsync(cancellationToken);
        var defaultModel = _catalog.Models.FirstOrDefault(model => model.Id == tenant.DefaultLlmModelId);
        if (defaultModel?.Provider == provider)
        {
            tenant.ChangeDefaultLlmModel(null);
            _auditLog.Record(AuditAction.DefaultLlmModelChanged, tenant.Id, new DefaultLlmModelChangedMetadata());
        }
    }
}
