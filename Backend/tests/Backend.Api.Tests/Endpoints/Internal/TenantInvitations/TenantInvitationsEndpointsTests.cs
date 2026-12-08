using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Api.Tests.Endpoints.Internal.TenantInvitations;

public sealed class TenantInvitationsEndpointsTests(ApiFactory factory, PostgresFixture postgres) : IClassFixture<ApiFactory>
{
    private const string InvitationsPath = "/api/internal/admin/invitations";

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Answers_unauthorized_when_the_caller_is_anonymous()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);

        using var response = await client.PostAsJsonAsync(InvitationsPath, InvitationBody(UniqueEmail()), TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Creates_a_pending_invitation_and_queues_its_email()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);
        var email = UniqueEmail();

        using var response = await client.PostAsJsonAsync(InvitationsPath, InvitationBody(email), TestContext.Current.CancellationToken);
        var invitation = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        invitation.GetProperty("email").GetString().Should().Be(email);
        invitation.GetProperty("role").GetString().Should().Be("Member");
        invitation.GetProperty("status").GetString().Should().Be("Pending");
        (await _records.QueuedEmailsToAsync(email)).Should().ContainSingle();
    }

    [Fact]
    public async Task Answers_a_conflict_when_the_address_is_already_invited()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);
        var email = UniqueEmail();
        using var first = await client.PostAsJsonAsync(InvitationsPath, InvitationBody(email), TestContext.Current.CancellationToken);

        using var second = await client.PostAsJsonAsync(InvitationsPath, InvitationBody(email), TestContext.Current.CancellationToken);
        var problem = await second.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
        problem.GetProperty("code").GetString().Should().Be(InvitationErrors.AlreadyInvited.Code);
    }

    [Fact]
    public async Task Forbids_a_member()
    {
        using var client = await SignedInClient.CreateAsync(
            factory, _records, userId => postgres.ChangeRoleAsync(userId, TenantRole.Member));

        using var create = await client.PostAsJsonAsync(InvitationsPath, InvitationBody(UniqueEmail()), TestContext.Current.CancellationToken);

        create.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static string UniqueEmail() => $"{Guid.CreateVersion7():N}@kb-agent.test";

    private static object InvitationBody(string email) => new { email, role = "Member" };
}
