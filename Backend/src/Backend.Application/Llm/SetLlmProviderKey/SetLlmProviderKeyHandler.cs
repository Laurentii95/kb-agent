using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Llm.SetLlmProviderKey;

/// <summary>
/// Verifies a provider key with its provider and stores it encrypted, replacing the previous key of the provider;
/// only the owners of the tenant set keys.
/// </summary>
public sealed class SetLlmProviderKeyHandler : IRequestHandler<SetLlmProviderKeyCommand, Result>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    private readonly ILlmClient _llmClient;

    private readonly ILlmKeyProtector _keyProtector;

    private readonly IAuditLog _auditLog;

    private readonly TimeProvider _timeProvider;

    public SetLlmProviderKeyHandler(
        ICurrentUser currentUser,
        IAppDbContext dbContext,
        ILlmClient llmClient,
        ILlmKeyProtector keyProtector,
        IAuditLog auditLog,
        TimeProvider timeProvider)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
        _llmClient = llmClient;
        _keyProtector = keyProtector;
        _auditLog = auditLog;
        _timeProvider = timeProvider;
    }

    public async Task<Result> Handle(SetLlmProviderKeyCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { TenantId: { } tenantId, TenantRole: { } role })
        {
            return AccountErrors.SessionInvalid;
        }

        if (role is not TenantRole.Owner)
        {
            return LlmErrors.KeysForbidden;
        }

        var apiKey = request.ApiKey.Trim();
        var check = await _llmClient.CheckKeyAsync(request.Provider, apiKey, cancellationToken);
        if (check is not LlmKeyCheck.Valid)
        {
            return check is LlmKeyCheck.Rejected
                ? LlmErrors.ApiKeyRejected(nameof(SetLlmProviderKeyCommand.ApiKey))
                : LlmErrors.ProviderUnavailable;
        }

        var key = await StoreAsync(tenantId, request.Provider, apiKey, cancellationToken);
        _auditLog.Record(AuditAction.LlmProviderKeySet, key.Id, new LlmProviderKeySetMetadata(request.Provider));
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private async Task<TenantLlmKey> StoreAsync(
        Guid tenantId, LlmProvider provider, string apiKey, CancellationToken cancellationToken)
    {
        var protectedKey = _keyProtector.Protect(apiKey);
        var suffix = apiKey[^TenantLlmKey.SuffixLength..];
        var now = _timeProvider.GetUtcNow();
        if (await _dbContext.TenantLlmKeys.FirstOrDefaultAsync(key => key.Provider == provider, cancellationToken) is { } existing)
        {
            existing.Replace(protectedKey, suffix, now);
            return existing;
        }

        var key = TenantLlmKey.Create(tenantId, provider, protectedKey, suffix, now);
        _dbContext.TenantLlmKeys.Add(key);
        return key;
    }
}
