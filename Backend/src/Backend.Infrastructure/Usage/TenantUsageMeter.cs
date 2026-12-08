using Backend.Application.Common.Abstractions;
using Backend.Application.Llm;
using Backend.Domain.Agent;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Usage;

/// <summary>Counts the monthly usage of the tenants and of their members in the application database, with atomic statements.</summary>
public sealed class TenantUsageMeter : ITenantUsageMeter
{
    private const short OwnerRole = (short)TenantRole.Owner;

    private readonly AppDbContext _dbContext;

    private readonly ICurrentUser _currentUser;

    private readonly TimeProvider _timeProvider;

    public TenantUsageMeter(AppDbContext dbContext, ICurrentUser currentUser, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public async Task<Result> CheckRemainingAsync(CancellationToken cancellationToken)
    {
        var month = TenantMonthlyUsage.MonthOf(_timeProvider.GetUtcNow());
        var tenantLimit = await _dbContext.Tenants.Select(tenant => tenant.MonthlyUsageLimitUsd).SingleAsync(cancellationToken);
        var tenantSpent = await _dbContext.TenantMonthlyUsages
            .Where(usage => usage.Month == month)
            .Select(usage => usage.CostUsd)
            .SingleOrDefaultAsync(cancellationToken);
        if (tenantSpent >= tenantLimit)
        {
            return AgentErrors.UsageLimitReached;
        }

        var userId = ActiveUserId();
        var member = await _dbContext.Memberships
            .Where(membership => membership.UserId == userId && membership.Role != TenantRole.Owner)
            .Select(membership => new
            {
                Limit = _dbContext.MemberLlmAccesses
                    .Where(access => access.MembershipId == membership.Id)
                    .Select(access => access.MonthlyUsageLimitUsd)
                    .FirstOrDefault(),
                Spent = _dbContext.MemberMonthlyUsages
                    .Where(usage => usage.MembershipId == membership.Id && usage.Month == month)
                    .Select(usage => usage.CostUsd)
                    .FirstOrDefault(),
            })
            .SingleOrDefaultAsync(cancellationToken);
        return member is not null && member.Spent >= member.Limit ? AgentErrors.MemberUsageLimitReached : Result.Success();
    }

    public async Task<Result<TenantUsageReservation>> TryReserveAsync(decimal costUsd, CancellationToken cancellationToken)
    {
        var tenantId = ActiveTenantId();
        var month = TenantMonthlyUsage.MonthOf(_timeProvider.GetUtcNow());
        var userId = ActiveUserId();
        var membershipId = await _dbContext.Memberships
            .Where(membership => membership.UserId == userId)
            .Select(membership => (Guid?)membership.Id)
            .SingleOrDefaultAsync(cancellationToken);
        if (!await TryReserveForTenantAsync(tenantId, month, costUsd, cancellationToken))
        {
            return AgentErrors.UsageLimitReached;
        }

        if (membershipId is { } memberId && !await TryReserveForMemberAsync(tenantId, memberId, month, costUsd, cancellationToken))
        {
            await AddToTenantAsync(tenantId, month, -costUsd, cancellationToken);
            return AgentErrors.MemberUsageLimitReached;
        }

        return new TenantUsageReservation(month, costUsd, membershipId);
    }

    public async Task SettleAsync(TenantUsageReservation reservation, decimal costUsd, CancellationToken cancellationToken)
    {
        var difference = costUsd - reservation.CostUsd;
        await AddToTenantAsync(ActiveTenantId(), reservation.Month, difference, cancellationToken);
        if (reservation.MembershipId is null)
        {
            return;
        }

        await _dbContext.Database.ExecuteSqlAsync(
            $"""
            UPDATE member_monthly_usages SET cost_usd = cost_usd + {difference}
            WHERE membership_id = {reservation.MembershipId} AND month = {reservation.Month}
            """,
            cancellationToken);
    }

    private async Task<bool> TryReserveForTenantAsync(Guid tenantId, DateOnly month, decimal costUsd, CancellationToken cancellationToken) =>
        await _dbContext.Database.ExecuteSqlAsync(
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
            cancellationToken) == 1;

    private async Task<bool> TryReserveForMemberAsync(
        Guid tenantId, Guid membershipId, DateOnly month, decimal costUsd, CancellationToken cancellationToken) =>
        await _dbContext.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO member_monthly_usages (id, tenant_id, membership_id, month, cost_usd)
            SELECT {Guid.CreateVersion7()}, {tenantId}, memberships.id, {month}, {costUsd}
            FROM memberships
            LEFT JOIN member_llm_access ON member_llm_access.membership_id = memberships.id
            WHERE memberships.id = {membershipId}
                AND (memberships.role = {OwnerRole}
                    OR member_llm_access.monthly_usage_limit_usd IS NULL
                    OR {costUsd} <= member_llm_access.monthly_usage_limit_usd)
            ON CONFLICT (membership_id, month) DO UPDATE SET cost_usd = member_monthly_usages.cost_usd + excluded.cost_usd
            WHERE NOT EXISTS (
                SELECT 1 FROM memberships
                JOIN member_llm_access ON member_llm_access.membership_id = memberships.id
                WHERE memberships.id = excluded.membership_id
                    AND memberships.role <> {OwnerRole}
                    AND member_monthly_usages.cost_usd + excluded.cost_usd > member_llm_access.monthly_usage_limit_usd)
            """,
            cancellationToken) == 1;

    private Task AddToTenantAsync(Guid tenantId, DateOnly month, decimal costUsd, CancellationToken cancellationToken) =>
        _dbContext.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO tenant_monthly_usages (id, tenant_id, month, cost_usd)
            VALUES ({Guid.CreateVersion7()}, {tenantId}, {month}, {costUsd})
            ON CONFLICT (tenant_id, month) DO UPDATE SET cost_usd = tenant_monthly_usages.cost_usd + excluded.cost_usd
            """,
            cancellationToken);

    private Guid ActiveTenantId() =>
        _currentUser.TenantId ?? throw new InvalidOperationException("The usage of a tenant is counted only in an active tenant.");

    private Guid ActiveUserId() =>
        _currentUser.UserId ?? throw new InvalidOperationException("The usage of a member is counted only for a signed-in user.");
}
