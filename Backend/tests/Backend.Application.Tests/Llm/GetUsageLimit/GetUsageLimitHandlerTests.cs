using AwesomeAssertions;
using Backend.Application.Llm.GetUsageLimit;
using Backend.Application.Llm.UpdateUsageLimit;
using Backend.Domain.Accounts;
using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using Backend.Testing;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Application.Tests.Llm.GetUsageLimit;

public sealed class GetUsageLimitHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private LlmCaller Caller => new(_host);

    private static DateOnly CurrentMonth => TenantMonthlyUsage.MonthOf(TimeProvider.System.GetUtcNow());

    [Fact]
    public async Task Returns_no_limit_and_nothing_spent_for_a_new_tenant()
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new GetUsageLimitQuery());

        result.Value.Should().Be(new UsageLimitDto(null, CurrentMonth, 0m));
    }

    [Fact]
    public async Task Returns_the_limit_and_the_cost_spent_in_the_current_month_only()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SendAsAsync(owner, new UpdateUsageLimitCommand(20m));
        await AddUsageAsync(owner, CurrentMonth, 3.25m);
        await AddUsageAsync(owner, CurrentMonth.AddMonths(-1), 15m);

        var result = await Caller.SendAsAsync(owner, new GetUsageLimitQuery());

        result.Value.Should().Be(new UsageLimitDto(20m, CurrentMonth, 3.25m));
    }

    [Fact]
    public async Task Lets_an_administrator_read_the_limit()
    {
        var owner = await postgres.CreateTenantAsync();
        var admin = await postgres.CreateMemberAsync(owner, TenantRole.Admin);

        var result = await Caller.SendAsAsync(admin, new GetUsageLimitQuery());

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Fails_when_the_caller_is_a_member_of_the_tenant()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);

        var result = await Caller.SendAsAsync(member, new GetUsageLimitQuery());

        result.Error.Should().Be(LlmErrors.SettingsForbidden);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(new GetUsageLimitQuery());

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private async Task AddUsageAsync(TestUser owner, DateOnly month, decimal costUsd)
    {
        await using var context = postgres.CreateDbContext(owner);
        await context.Database.ExecuteSqlAsync(
            $"INSERT INTO tenant_monthly_usages (id, tenant_id, month, cost_usd) VALUES ({Guid.CreateVersion7()}, {owner.ActiveTenantId}, {month}, {costUsd})",
            TestContext.Current.CancellationToken);
    }
}
