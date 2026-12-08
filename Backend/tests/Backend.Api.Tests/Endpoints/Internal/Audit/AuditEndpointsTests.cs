using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Api.Tests.Endpoints.Internal.Audit;

public sealed class AuditEndpointsTests(ApiFactory factory, PostgresFixture postgres) : IClassFixture<ApiFactory>
{
    private const string SearchPath = "/api/internal/admin/audit-events/search";

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Answers_unauthorized_when_the_caller_is_anonymous()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);

        using var response = await client.PostAsJsonAsync(SearchPath, new { }, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Searches_the_audit_trail_of_the_tenant()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);

        using var response = await client.PostAsJsonAsync(
            $"{SearchPath}?sort=OccurredAtAsc", new { action = new[] { "TenantCreated" } }, TestContext.Current.CancellationToken);
        var page = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var created = page.GetProperty("items").EnumerateArray().Single();
        created.GetProperty("actorType").GetString().Should().Be("User");
        created.GetProperty("entityType").GetString().Should().Be("Tenant");
    }

    [Fact]
    public async Task Answers_a_validation_problem_when_the_time_range_is_reversed()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);

        using var response = await client.PostAsJsonAsync(
            SearchPath,
            new { occurredFrom = "2030-01-02T00:00:00Z", occurredTo = "2030-01-01T00:00:00Z" },
            TestContext.Current.CancellationToken);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        problem.GetProperty("errors").TryGetProperty("occurredTo", out _).Should().BeTrue();
    }

    [Fact]
    public async Task Forbids_a_member()
    {
        using var client = await SignedInClient.CreateAsync(
            factory, _records, userId => postgres.ChangeRoleAsync(userId, TenantRole.Member));

        using var response = await client.PostAsJsonAsync(SearchPath, new { }, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
