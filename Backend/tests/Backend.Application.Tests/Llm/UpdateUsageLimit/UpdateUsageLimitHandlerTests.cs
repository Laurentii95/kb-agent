using System.Globalization;
using AwesomeAssertions;
using Backend.Application.Llm.UpdateUsageLimit;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using Backend.Testing;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Application.Tests.Llm.UpdateUsageLimit;

public sealed class UpdateUsageLimitHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private readonly DatabaseRecords _records = new(postgres);

    private LlmCaller Caller => new(_host);

    [Fact]
    public async Task Saves_the_limit_and_records_the_change()
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new UpdateUsageLimitCommand(25.5m));

        result.IsSuccess.Should().BeTrue();
        (await LimitOfAsync(owner)).Should().Be(25.5m);
        (await _records.AuditEventsOfAsync(owner.ActiveTenantId)).Select(auditEvent => auditEvent.Action)
            .Should().EndWith(AuditAction.UsageLimitChanged);
    }

    [Fact]
    public async Task Removes_the_limit()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SendAsAsync(owner, new UpdateUsageLimitCommand(10m));

        await Caller.SendAsAsync(owner, new UpdateUsageLimitCommand(null));

        (await LimitOfAsync(owner)).Should().BeNull();
    }

    [Fact]
    public async Task Records_nothing_when_the_limit_stays_the_same()
    {
        var owner = await postgres.CreateTenantAsync();
        await Caller.SendAsAsync(owner, new UpdateUsageLimitCommand(10m));
        var eventCount = (await _records.AuditEventsOfAsync(owner.ActiveTenantId)).Count;

        await Caller.SendAsAsync(owner, new UpdateUsageLimitCommand(10.00m));

        (await _records.AuditEventsOfAsync(owner.ActiveTenantId)).Should().HaveCount(eventCount);
    }

    [Fact]
    public async Task Lets_an_administrator_change_the_limit()
    {
        var owner = await postgres.CreateTenantAsync();
        var admin = await postgres.CreateMemberAsync(owner, TenantRole.Admin);

        var result = await Caller.SendAsAsync(admin, new UpdateUsageLimitCommand(5m));

        result.IsSuccess.Should().BeTrue();
        (await LimitOfAsync(owner)).Should().Be(5m);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("1000000.01")]
    [InlineData("1.234")]
    public async Task Fails_when_the_limit_is_not_a_valid_amount(string limit)
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(
            owner, new UpdateUsageLimitCommand(decimal.Parse(limit, CultureInfo.InvariantCulture)));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(UpdateUsageLimitCommand.MonthlyLimitUsd), LlmErrors.UsageLimitInvalidCode));
        (await LimitOfAsync(owner)).Should().BeNull();
    }

    [Fact]
    public async Task Fails_when_the_caller_is_a_member()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);

        var result = await Caller.SendAsAsync(member, new UpdateUsageLimitCommand(5m));

        result.Error.Should().Be(LlmErrors.SettingsForbidden);
    }

    [Fact]
    public async Task Fails_when_the_caller_is_anonymous()
    {
        var result = await _host.SendAsync(new UpdateUsageLimitCommand(5m));

        result.Error.Should().Be(AccountErrors.SessionInvalid);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private async Task<decimal?> LimitOfAsync(TestUser owner)
    {
        await using var context = postgres.CreateDbContext(owner);
        return await context.Tenants.Select(tenant => tenant.MonthlyUsageLimitUsd).SingleAsync(TestContext.Current.CancellationToken);
    }
}
