using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Backend.Testing;
using Xunit;

namespace Backend.Api.Tests.Endpoints.Internal.Tenants;

public sealed class TenantsEndpointsTests(ApiFactory factory, PostgresFixture postgres) : IClassFixture<ApiFactory>
{
    private const string TenantsPath = "/api/internal/tenants";

    private const string TenantName = "Bianchi Studio";

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Creates_the_tenant_and_makes_it_the_active_tenant_of_a_session_without_one()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records, postgres.RemoveMembershipsAsync);

        using var created = await client.PostAsJsonAsync(TenantsPath, new { name = TenantName }, TestContext.Current.CancellationToken);
        var tenant = await created.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        using var session = await AntiforgeryClient.RenewTokenAsync(client);
        var body = await session.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        created.StatusCode.Should().Be(HttpStatusCode.Created);
        (tenant.GetProperty("name").GetString(), tenant.GetProperty("role").GetString()).Should().Be((TenantName, "Owner"));
        body.GetProperty("tenant").GetProperty("id").GetGuid().Should().Be(tenant.GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task Answers_with_the_invalid_field_when_the_name_is_blank()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);

        using var response = await client.PostAsJsonAsync(TenantsPath, new { name = " " }, TestContext.Current.CancellationToken);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        problem.GetProperty("errors").GetProperty("name")[0].GetString()
            .Should().Be("Enter a workspace name of at most 200 characters.");
    }

    [Fact]
    public async Task Rejects_an_anonymous_creation()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);

        using var response = await client.PostAsJsonAsync(TenantsPath, new { name = TenantName }, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
