using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Backend.Testing;
using Xunit;

namespace Backend.Api.Tests.Endpoints.Internal.Account;

public sealed class SwitchTenantEndpointsTests(ApiFactory factory, PostgresFixture postgres) : IClassFixture<ApiFactory>
{
    private const string TenantsPath = "/api/internal/account/tenants";

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Switches_the_session_to_another_tenant_of_the_user_with_the_role_there()
    {
        var other = await postgres.CreateTenantAsync();
        using var client = await SignedInClient.CreateAsync(factory, _records, userId => postgres.AddMembershipAsync(other, userId));

        using var switched = await client.PostAsJsonAsync(
            $"{TenantsPath}/{other.ActiveTenantId}/switch", new { }, TestContext.Current.CancellationToken);
        using var session = await AntiforgeryClient.RenewTokenAsync(client);
        var body = await session.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        switched.StatusCode.Should().Be(HttpStatusCode.NoContent);
        body.GetProperty("tenant").GetProperty("id").GetGuid().Should().Be(other.ActiveTenantId);
        body.GetProperty("tenant").GetProperty("role").GetString().Should().Be("Member");
    }

    [Fact]
    public async Task Answers_not_found_when_the_user_is_not_a_member_of_the_tenant()
    {
        var other = await postgres.CreateTenantAsync();
        using var client = await SignedInClient.CreateAsync(factory, _records);

        using var response = await client.PostAsJsonAsync(
            $"{TenantsPath}/{other.ActiveTenantId}/switch", new { }, TestContext.Current.CancellationToken);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        problem.GetProperty("code").GetString().Should().Be("tenants.not_found");
    }

    [Fact]
    public async Task Rejects_an_anonymous_switch()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);

        using var response = await client.PostAsJsonAsync(
            $"{TenantsPath}/{Guid.CreateVersion7()}/switch", new { }, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
