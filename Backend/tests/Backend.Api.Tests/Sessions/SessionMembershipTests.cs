using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Api.Tests.Sessions;

public sealed class SessionMembershipTests(ApiFactory factory, PostgresFixture postgres) : IClassFixture<ApiFactory>
{
    private const string InvitationsSearchPath = "/api/internal/admin/invitations/search";

    private const string SessionPath = "/api/internal/account/session";

    private const string CollectionsSearchPath = "/api/internal/collections/search";

    private const string UserTenantsSearchPath = "/api/internal/account/tenants/search";

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Ends_the_session_once_the_membership_in_the_active_tenant_is_removed()
    {
        var userId = Guid.Empty;
        using var client = await SignedInClient.CreateAsync(factory, _records, id =>
        {
            userId = id;
            return Task.CompletedTask;
        });
        await postgres.RemoveMembershipsAsync(userId);

        using var search = await client.PostAsJsonAsync(InvitationsSearchPath, new { }, TestContext.Current.CancellationToken);
        using var session = await client.GetAsync(SessionPath, TestContext.Current.CancellationToken);

        (search.StatusCode, session.StatusCode).Should().Be((HttpStatusCode.Unauthorized, HttpStatusCode.NoContent));
    }

    [Fact]
    public async Task Signs_in_without_an_active_tenant_when_the_user_belongs_to_no_tenant()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records, postgres.RemoveMembershipsAsync);

        using var session = await client.GetAsync(SessionPath, TestContext.Current.CancellationToken);
        using var tenants = await client.PostAsJsonAsync(UserTenantsSearchPath, new { }, TestContext.Current.CancellationToken);
        var body = await session.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        (session.StatusCode, tenants.StatusCode).Should().Be((HttpStatusCode.OK, HttpStatusCode.OK));
        body.GetProperty("tenant").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task Refuses_the_data_of_a_tenant_to_a_session_without_an_active_tenant()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records, postgres.RemoveMembershipsAsync);

        using var search = await client.PostAsJsonAsync(CollectionsSearchPath, new { }, TestContext.Current.CancellationToken);

        search.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Applies_the_current_role_once_the_membership_changes()
    {
        var userId = Guid.Empty;
        using var client = await SignedInClient.CreateAsync(factory, _records, id =>
        {
            userId = id;
            return Task.CompletedTask;
        });
        await postgres.ChangeRoleAsync(userId, TenantRole.Member);

        using var search = await client.PostAsJsonAsync(InvitationsSearchPath, new { }, TestContext.Current.CancellationToken);
        using var session = await client.GetAsync(SessionPath, TestContext.Current.CancellationToken);
        var body = await session.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        search.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        body.GetProperty("tenant").GetProperty("role").GetString().Should().Be("Member");
    }
}
