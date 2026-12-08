using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Api.Tests.Endpoints.Internal.UsageLimit;

public sealed class UsageLimitEndpointsTests(ApiFactory factory, PostgresFixture postgres) : IClassFixture<ApiFactory>
{
    private const string UsageLimitPath = "/api/internal/admin/usage-limit";

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Answers_unauthorized_when_the_caller_is_anonymous()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);

        using var read = await client.GetAsync(UsageLimitPath, TestContext.Current.CancellationToken);

        read.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Sets_and_reads_the_limit_with_the_cost_spent_in_the_month()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);

        using var update = await client.PutAsJsonAsync(UsageLimitPath, new { monthlyLimitUsd = 12.5m }, TestContext.Current.CancellationToken);
        var usageLimit = await client.GetFromJsonAsync<JsonElement>(UsageLimitPath, TestContext.Current.CancellationToken);

        update.StatusCode.Should().Be(HttpStatusCode.NoContent);
        usageLimit.GetProperty("monthlyLimitUsd").GetDecimal().Should().Be(12.5m);
        usageLimit.GetProperty("spentUsd").GetDecimal().Should().Be(0m);
        usageLimit.GetProperty("month").GetString().Should().EndWith("-01");
    }

    [Fact]
    public async Task Reports_an_invalid_limit_on_the_limit_field()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);

        using var update = await client.PutAsJsonAsync(UsageLimitPath, new { monthlyLimitUsd = -1m }, TestContext.Current.CancellationToken);
        var problem = await update.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        update.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        problem.GetProperty("errors").EnumerateObject().Select(field => field.Name).Should().Equal("monthlyLimitUsd");
    }

    [Fact]
    public async Task Forbids_a_member()
    {
        using var client = await SignedInClient.CreateAsync(
            factory, _records, userId => postgres.ChangeRoleAsync(userId, TenantRole.Member));

        using var read = await client.GetAsync(UsageLimitPath, TestContext.Current.CancellationToken);
        using var update = await client.PutAsJsonAsync(UsageLimitPath, new { monthlyLimitUsd = 1m }, TestContext.Current.CancellationToken);

        (read.StatusCode, update.StatusCode).Should().Be((HttpStatusCode.Forbidden, HttpStatusCode.Forbidden));
    }
}
