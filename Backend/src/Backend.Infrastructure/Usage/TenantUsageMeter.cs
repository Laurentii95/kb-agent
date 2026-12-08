using Backend.Application.Common.Abstractions;
using Backend.Application.Llm;
using Backend.Domain.Tenants;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Usage;

/// <summary>Counts the monthly usage of the tenants in the application database, with atomic statements.</summary>
public sealed class TenantUsageMeter : ITenantUsageMeter
{
    private readonly AppDbContext _dbContext;

    private readonly ICurrentUser _currentUser;

    private readonly TimeProvider _timeProvider;

    public TenantUsageMeter(AppDbContext dbContext, ICurrentUser currentUser, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public async Task<bool> HasRemainingAsync(CancellationToken cancellationToken)
    {
        var month = TenantMonthlyUsage.MonthOf(_timeProvider.GetUtcNow());
        var limit = await _dbContext.Tenants.Select(tenant => tenant.MonthlyUsageLimitUsd).SingleAsync(cancellationToken);
        if (limit is null)
        {
            return true;
        }

        var spent = await _dbContext.TenantMonthlyUsages
            .Where(usage => usage.Month == month)
            .Select(usage => usage.CostUsd)
            .SingleOrDefaultAsync(cancellationToken);
        return spent < limit;
    }

    public async Task<TenantUsageReservation?> TryReserveAsync(decimal costUsd, CancellationToken cancellationToken)
    {
        var tenantId = ActiveTenantId();
        var month = TenantMonthlyUsage.MonthOf(_timeProvider.GetUtcNow());
        var reserved = await _dbContext.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO tenant_monthly_usages (id, tenant_id, month, cost_usd)
            SELECT {Guid.CreateVersion7()}, tenants.id, {month}, {costUsd}
            FROM tenants
            WHERE tenants.id = {tenantId}
                AND (tenants.monthly_usage_limit_usd IS NULL OR {costUsd} <= tenants.monthly_usage_limit_usd)
            ON CONFLICT (tenant_id, month) DO UPDATE SET cost_usd = tenant_monthly_usages.cost_usd + excluded.cost_usd
            WHERE NOT EXISTS (
                SELECT 1 FROM tenants
                WHERE tenants.id = excluded.tenant_id
                    AND tenant_monthly_usages.cost_usd + excluded.cost_usd > tenants.monthly_usage_limit_usd)
            """,
            cancellationToken);
        return reserved == 1 ? new TenantUsageReservation(month, costUsd) : null;
    }

    public Task SettleAsync(TenantUsageReservation reservation, decimal costUsd, CancellationToken cancellationToken) =>
        _dbContext.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO tenant_monthly_usages (id, tenant_id, month, cost_usd)
            VALUES ({Guid.CreateVersion7()}, {ActiveTenantId()}, {reservation.Month}, {costUsd - reservation.CostUsd})
            ON CONFLICT (tenant_id, month) DO UPDATE SET cost_usd = tenant_monthly_usages.cost_usd + excluded.cost_usd
            """,
            cancellationToken);

    private Guid ActiveTenantId() =>
        _currentUser.TenantId ?? throw new InvalidOperationException("The usage of a tenant is counted only in an active tenant.");
}
