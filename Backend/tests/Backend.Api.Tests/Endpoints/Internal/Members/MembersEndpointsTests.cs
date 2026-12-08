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
    public async Task Answers_a_conflict_when_the_owner_changes_their_own_role()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);
        var ownId = await OwnMembershipIdAsync(client);

        using var response = await client.PutAsJsonAsync($"{MembersPath}/{ownId}", new { role = "Member" }, TestContext.Current.CancellationToken);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        problem.GetProperty("code").GetString().Should().Be(MembershipErrors.OwnerUnchangeable.Code);
    }

    [Fact]
    public async Task Answers_a_validation_problem_when_the_new_role_is_owner()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);

        using var response = await client.PutAsJsonAsync(
            $"{MembersPath}/{Guid.CreateVersion7()}", new { role = "Owner" }, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Answers_not_found_when_the_removed_member_does_not_exist()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);

        using var response = await client.DeleteAsync($"{MembersPath}/{Guid.CreateVersion7()}", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Answers_not_found_when_the_new_owner_does_not_exist()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);

        using var response = await client.PostAsJsonAsync(
            $"{MembersPath}/{Guid.CreateVersion7()}/transfer-ownership",
            new { password = SignedInClient.Password },
            TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Forbids_an_administrator_to_transfer_the_ownership()
    {
        using var client = await SignedInClient.CreateAsync(
            factory, _records, userId => postgres.ChangeRoleAsync(userId, TenantRole.Admin));

        using var response = await client.PostAsJsonAsync(
            $"{MembersPath}/{Guid.CreateVersion7()}/transfer-ownership",
            new { password = SignedInClient.Password },
            TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Forbids_a_member()
    {
        using var client = await SignedInClient.CreateAsync(
            factory, _records, userId => postgres.ChangeRoleAsync(userId, TenantRole.Member));

        using var response = await client.PostAsJsonAsync($"{MembersPath}/search", new { }, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static async Task<string?> OwnMembershipIdAsync(HttpClient client)
    {
        using var search = await client.PostAsJsonAsync($"{MembersPath}/search", new { }, TestContext.Current.CancellationToken);
        var page = await search.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return page.GetProperty("items").EnumerateArray().Single().GetProperty("id").GetString();
    }
}
