using AwesomeAssertions;
using Backend.Application.Llm;
using Backend.Domain.Agent;
using Backend.Domain.Common;
using Backend.Infrastructure.Persistence;
using Backend.Infrastructure.Usage;
using Backend.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace Backend.Infrastructure.Tests.Usage;

public sealed class TenantUsageMeterTests(PostgresFixture postgres)
{
    private const int ConcurrentReservations = 20;

    private static readonly DateTimeOffset Now = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _clock = new(Now);

    [Fact]
    public async Task Reserves_any_cost_when_the_tenant_has_no_limit()
    {
        var owner = await postgres.CreateTenantAsync();

        var reservation = await ReserveAsync(owner, 1_000_000m);

        reservation.Should().BeEquivalentTo(new { Month = new DateOnly(2026, 12, 1), CostUsd = 1_000_000m });
        (await SpentAsync(owner)).Should().Be(1_000_000m);
    }

    [Fact]
    public async Task Reserves_the_costs_that_fit_in_the_limit()
    {
        var owner = await postgres.CreateTenantAsync();
        await SetLimitAsync(owner, 10m);

        var first = await ReserveAsync(owner, 4m);
        var second = await ReserveAsync(owner, 6m);

        first.Should().NotBeNull();
        second.Should().NotBeNull();
        (await SpentAsync(owner)).Should().Be(10m);
    }

    [Fact]
    public async Task Refuses_a_cost_that_would_exceed_the_limit()
    {
        var owner = await postgres.CreateTenantAsync();
        await SetLimitAsync(owner, 10m);
        await ReserveAsync(owner, 6m);

        var reservation = await ReserveAsync(owner, 5m);

        reservation.Should().BeNull();
        (await SpentAsync(owner)).Should().Be(6m);
    }

    [Fact]
    public async Task Refuses_a_first_cost_of_the_month_beyond_the_limit()
    {
        var owner = await postgres.CreateTenantAsync();
        await SetLimitAsync(owner, 1m);

        var reservation = await ReserveAsync(owner, 2m);

        reservation.Should().BeNull();
        (await SpentAsync(owner)).Should().Be(0m);
    }

    [Fact]
    public async Task Applies_a_lowered_limit_to_the_next_reservation()
    {
        var owner = await postgres.CreateTenantAsync();
        await SetLimitAsync(owner, 10m);
        await ReserveAsync(owner, 4m);
        await SetLimitAsync(owner, 5m);

        var reservation = await ReserveAsync(owner, 2m);

        reservation.Should().BeNull();
    }

    [Fact]
    public async Task Replaces_the_reserved_cost_with_the_real_one()
    {
        var owner = await postgres.CreateTenantAsync();
        await SetLimitAsync(owner, 10m);
        var reservation = await ReserveAsync(owner, 4m);

        await using (var context = postgres.CreateDbContext(owner))
        {
            await Meter(context, owner).SettleAsync(reservation!, 1.5m, TestContext.Current.CancellationToken);
        }

        (await SpentAsync(owner)).Should().Be(1.5m);
    }

    [Fact]
    public async Task Settles_in_the_month_of_the_reservation()
    {
        var owner = await postgres.CreateTenantAsync();
        var reservation = await ReserveAsync(owner, 4m);
        _clock.Advance(TimeSpan.FromDays(31));

        await using (var context = postgres.CreateDbContext(owner))
        {
            await Meter(context, owner).SettleAsync(reservation!, 3m, TestContext.Current.CancellationToken);
        }

        await using var read = postgres.CreateDbContext(owner);
        (await read.TenantMonthlyUsages.Select(usage => new { usage.Month, usage.CostUsd }).ToListAsync(TestContext.Current.CancellationToken))
            .Should().BeEquivalentTo(new[] { new { Month = new DateOnly(2026, 12, 1), CostUsd = 3m } });
    }

    [Fact]
    public async Task Tells_whether_the_tenant_spent_less_than_its_limit_in_the_current_month()
    {
        var owner = await postgres.CreateTenantAsync();
        await SetLimitAsync(owner, 1m);
        var before = await HasRemainingAsync(owner);
        await ReserveAsync(owner, 1m);
        var reached = await HasRemainingAsync(owner);
        _clock.Advance(TimeSpan.FromDays(31));

        var nextMonth = await HasRemainingAsync(owner);

        (before, reached, nextMonth).Should().Be((true, false, true));
    }

    [Fact]
    public async Task Never_exceeds_the_limit_with_concurrent_reservations()
    {
        var owner = await postgres.CreateTenantAsync();
        await SetLimitAsync(owner, 10m);

        var reservations = await Task.WhenAll(Enumerable.Range(0, ConcurrentReservations).Select(_ => ReserveAsync(owner, 1m)));

        reservations.Count(reservation => reservation is not null).Should().Be(10);
        (await SpentAsync(owner)).Should().Be(10m);
    }

    [Fact]
    public async Task Counts_only_the_usage_of_the_active_tenant()
    {
        var owner = await postgres.CreateTenantAsync();
        var other = await postgres.CreateTenantAsync();
        await SetLimitAsync(owner, 1m);
        await ReserveAsync(other, 5m);

        var reservation = await ReserveAsync(owner, 1m);

        reservation.Should().NotBeNull();
        (await SpentAsync(owner)).Should().Be(1m);
    }

    [Fact]
    public async Task Refuses_a_cost_that_would_exceed_the_limit_of_the_member_without_charging_the_tenant()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);
        await postgres.SetMemberLlmAccessAsync(owner, member.Id, access => access.ChangeUsageLimit(5m));
        await ReserveAsync(member, 4m);

        var result = await TryReserveAsync(member, 2m);

        result.Error.Should().Be(AgentErrors.MemberUsageLimitReached);
        (await SpentAsync(owner)).Should().Be(4m);
        (await MemberSpentAsync(owner)).Should().Equal(4m);
    }

    [Fact]
    public async Task Refuses_with_the_tenant_limit_first()
    {
        var owner = await postgres.CreateTenantAsync();
        await SetLimitAsync(owner, 1m);
        var member = await postgres.CreateMemberAsync(owner);
        await postgres.SetMemberLlmAccessAsync(owner, member.Id, access => access.ChangeUsageLimit(1m));

        var result = await TryReserveAsync(member, 2m);

        result.Error.Should().Be(AgentErrors.UsageLimitReached);
    }

    [Fact]
    public async Task Ignores_a_limit_stored_for_the_owner()
    {
        var owner = await postgres.CreateTenantAsync();
        await postgres.SetMemberLlmAccessAsync(owner, owner.Id, access => access.ChangeUsageLimit(0m));

        var reservation = await ReserveAsync(owner, 3m);

        reservation.Should().NotBeNull();
        (await CheckRemainingAsync(owner)).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Replaces_the_reserved_cost_of_the_member_with_the_real_one()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);
        var reservation = await ReserveAsync(member, 4m);

        await using (var context = postgres.CreateDbContext(member))
        {
            await Meter(context, member).SettleAsync(reservation!, 0.5m, TestContext.Current.CancellationToken);
        }

        (await MemberSpentAsync(owner)).Should().Equal(0.5m);
    }

    [Fact]
    public async Task Tells_that_the_member_reached_their_limit()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);
        await postgres.SetMemberLlmAccessAsync(owner, member.Id, access => access.ChangeUsageLimit(2m));
        await ReserveAsync(member, 2m);

        var result = await CheckRemainingAsync(member);

        result.Error.Should().Be(AgentErrors.MemberUsageLimitReached);
    }

    private TenantUsageMeter Meter(AppDbContext context, TestUser user) => new(context, user, _clock);

    private async Task<TenantUsageReservation?> ReserveAsync(TestUser user, decimal costUsd)
    {
        var result = await TryReserveAsync(user, costUsd);
        return result.IsSuccess ? result.Value : null;
    }

    private async Task<Result<TenantUsageReservation>> TryReserveAsync(TestUser user, decimal costUsd)
    {
        await using var context = postgres.CreateDbContext(user);
        return await Meter(context, user).TryReserveAsync(costUsd, TestContext.Current.CancellationToken);
    }

    private async Task<bool> HasRemainingAsync(TestUser user) => (await CheckRemainingAsync(user)).IsSuccess;

    private async Task<Result> CheckRemainingAsync(TestUser user)
    {
        await using var context = postgres.CreateDbContext(user);
        return await Meter(context, user).CheckRemainingAsync(TestContext.Current.CancellationToken);
    }

    private async Task<List<decimal>> MemberSpentAsync(TestUser owner)
    {
        await using var context = postgres.CreateDbContext(owner);
        return await context.MemberMonthlyUsages
            .Join(context.Memberships.Where(membership => membership.UserId != owner.Id), usage => usage.MembershipId, membership => membership.Id, (usage, _) => usage.CostUsd)
            .ToListAsync(TestContext.Current.CancellationToken);
    }

    private async Task SetLimitAsync(TestUser owner, decimal limitUsd)
    {
        await using var context = postgres.CreateDbContext(owner);
        (await context.Tenants.SingleAsync(TestContext.Current.CancellationToken)).ChangeUsageLimit(limitUsd);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private async Task<decimal> SpentAsync(TestUser user)
    {
        await using var context = postgres.CreateDbContext(user);
        return await context.TenantMonthlyUsages.Select(usage => usage.CostUsd).SingleOrDefaultAsync(TestContext.Current.CancellationToken);
    }
}
