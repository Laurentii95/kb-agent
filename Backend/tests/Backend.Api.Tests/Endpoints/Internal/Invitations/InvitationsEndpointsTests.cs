using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Api.Tests.Endpoints.Internal.Invitations;

public sealed class InvitationsEndpointsTests(ApiFactory factory, PostgresFixture postgres) : IClassFixture<ApiFactory>
{
    private const string AdminInvitationsPath = "/api/internal/admin/invitations";

    private const string InvitationsPath = "/api/internal/invitations";

    private const string LoginPath = "/api/internal/account/login";

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Lets_an_anonymous_caller_read_and_accept_an_invitation_then_sign_in_to_the_tenant()
    {
        var (email, link) = await InviteAsync();
        using var client = await AntiforgeryClient.CreateAsync(factory);

        using var inspect = await client.PostAsJsonAsync(
            $"{InvitationsPath}/{link["invitationId"]}/inspect",
            new { tenantId = link["tenantId"], token = link["token"] },
            TestContext.Current.CancellationToken);
        var invitation = await inspect.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        using var accept = await client.PostAsJsonAsync(
            $"{InvitationsPath}/{link["invitationId"]}/accept",
            new { tenantId = link["tenantId"], token = link["token"], password = SignedInClient.Password, language = "En" },
            TestContext.Current.CancellationToken);
        using var login = await client.PostAsJsonAsync(
            LoginPath, new { email, password = SignedInClient.Password }, TestContext.Current.CancellationToken);

        inspect.StatusCode.Should().Be(HttpStatusCode.OK);
        invitation.GetProperty("email").GetString().Should().Be(email);
        invitation.GetProperty("accountExists").GetBoolean().Should().BeFalse();
        accept.StatusCode.Should().Be(HttpStatusCode.NoContent);
        login.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Answers_the_link_invalid_error_when_the_token_is_wrong()
    {
        var (_, link) = await InviteAsync();
        using var client = await AntiforgeryClient.CreateAsync(factory);

        using var accept = await client.PostAsJsonAsync(
            $"{InvitationsPath}/{link["invitationId"]}/accept",
            new { tenantId = link["tenantId"], token = "wrong", password = SignedInClient.Password, language = "En" },
            TestContext.Current.CancellationToken);
        var problem = await accept.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        accept.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        problem.GetProperty("code").GetString().Should().Be(InvitationErrors.LinkInvalid.Code);
    }

    private async Task<(string Email, Dictionary<string, string> Link)> InviteAsync()
    {
        using var admin = await SignedInClient.CreateAsync(factory, _records);
        var email = $"{Guid.CreateVersion7():N}@kb-agent.test";
        using var created = await admin.PostAsJsonAsync(
            AdminInvitationsPath, new { email, role = "Member" }, TestContext.Current.CancellationToken);
        var link = (await _records.QueuedEmailsToAsync(email)).Single().Link;
        return (email, link.Fragment.TrimStart('#').Split('&')
            .Select(pair => pair.Split('=', 2))
            .ToDictionary(pair => pair[0], pair => Uri.UnescapeDataString(pair[1])));
    }
}
