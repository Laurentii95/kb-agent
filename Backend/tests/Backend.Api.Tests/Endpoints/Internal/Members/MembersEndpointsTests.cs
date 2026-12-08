using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Api.Tests.Endpoints.Internal.Members;

public sealed class MembersEndpointsTests(ApiFactory factory, PostgresFixture postgres) : IClassFixture<ApiFactory>
{
    private const string MembersPath = "/api/internal/admin/members";

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Answers_unauthorized_when_the_caller_is_anonymous()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);

        using var response = await client.PostAsJsonAsync($"{MembersPath}/search", new { }, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Searches_the_members_of_the_tenant()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);

        using var response = await client.PostAsJsonAsync(
            $"{MembersPath}/search?sort=EmailAsc", new { role = new[] { "Owner" } }, TestContext.Current.CancellationToken);
        var page = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var owner = page.GetProperty("items").EnumerateArray().Single();
        owner.GetProperty("role").GetString().Should().Be("Owner");
        owner.GetProperty("canRemove").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task Forbids_a_member()
    {
        using var client = await SignedInClient.CreateAsync(
            factory, _records, userId => postgres.ChangeRoleAsync(userId, TenantRole.Member));

        using var response = await client.PostAsJsonAsync($"{MembersPath}/search", new { }, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
