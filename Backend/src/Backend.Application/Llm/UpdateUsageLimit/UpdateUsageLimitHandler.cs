using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Domain.Llm;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Llm.UpdateUsageLimit;

/// <summary>Changes the monthly usage limit of the active tenant; only its owners and administrators change it.</summary>
public sealed class UpdateUsageLimitHandler : IRequestHandler<UpdateUsageLimitCommand, Result>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    private readonly IAuditLog _auditLog;

    public UpdateUsageLimitHandler(ICurrentUser currentUser, IAppDbContext dbContext, IAuditLog auditLog)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
        _auditLog = auditLog;
    }

    public async Task<Result> Handle(UpdateUsageLimitCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { TenantId: not null, TenantRole: { } role })
        {
            return AccountErrors.SessionInvalid;
        }

        if (!LlmRules.ManagesSettings(role))
        {
            return LlmErrors.SettingsForbidden;
        }

        var tenant = await _dbContext.Tenants.SingleAsync(cancellationToken);
        if (tenant.MonthlyUsageLimitUsd == request.MonthlyLimitUsd)
        {
            return Result.Success();
        }

        _auditLog.Record(
            AuditAction.UsageLimitChanged, tenant.Id, new UsageLimitChangedMetadata(tenant.MonthlyUsageLimitUsd, request.MonthlyLimitUsd));
        tenant.ChangeUsageLimit(request.MonthlyLimitUsd);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
