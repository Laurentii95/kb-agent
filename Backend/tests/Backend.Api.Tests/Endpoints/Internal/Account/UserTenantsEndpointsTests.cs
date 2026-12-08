using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Backend.Testing;
using Xunit;

namespace Backend.Api.Tests.Endpoints.Internal.Account;

public sealed class UserTenantsEndpointsTests(ApiFactory factory, PostgresFixture postgres) : IClassFixture<ApiFactory>
{
    private const string SearchPath = "/api/internal/account/tenants/search";

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Returns_the_tenants_of_the_signed_in_user()
    {
        var other = await postgres.CreateTenantAsync();
        using var client = await SignedInClient.CreateAsync(factory, _records, userId => postgres.AddMembershipAsync(other, userId));

        using var response = await client.PostAsJsonAsync(SearchPath, new { }, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.GetProperty("totalCount").GetInt32().Should().Be(2);
        body.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("role").GetString())
            .Should().BeEquivalentTo(["Owner", "Member"]);
    }

    [Fact]
    public async Task Rejects_an_anonymous_caller()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);

        using var response = await client.PostAsJsonAsync(SearchPath, new { }, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Rejects_an_unknown_sort()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);

        using var response = await client.PostAsJsonAsync($"{SearchPath}?sort=Unknown", new { }, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
