using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Llm.GetUsageLimit;

/// <summary>
/// Returns the monthly usage limit of the active tenant and the estimated cost it spent in the current month to its
/// owners and administrators.
/// </summary>
public sealed class GetUsageLimitHandler : IRequestHandler<GetUsageLimitQuery, Result<UsageLimitDto>>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    private readonly TimeProvider _timeProvider;

    public GetUsageLimitHandler(ICurrentUser currentUser, IAppDbContext dbContext, TimeProvider timeProvider)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task<Result<UsageLimitDto>> Handle(GetUsageLimitQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { TenantId: not null, TenantRole: { } role })
        {
            return AccountErrors.SessionInvalid;
        }

        if (!LlmRules.ManagesSettings(role))
        {
            return LlmErrors.SettingsForbidden;
        }

        var month = TenantMonthlyUsage.MonthOf(_timeProvider.GetUtcNow());
        var limit = await _dbContext.Tenants.Select(tenant => tenant.MonthlyUsageLimitUsd).SingleAsync(cancellationToken);
        var spent = await _dbContext.TenantMonthlyUsages
            .Where(usage => usage.Month == month)
            .Select(usage => usage.CostUsd)
            .SingleOrDefaultAsync(cancellationToken);
        return new UsageLimitDto(limit, month, spent);
    }
}
