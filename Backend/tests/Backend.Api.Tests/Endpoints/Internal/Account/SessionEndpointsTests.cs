using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Backend.Api.Endpoints.Internal.Account;
using Backend.Testing;
using Xunit;

namespace Backend.Api.Tests.Endpoints.Internal.Account;

public sealed class SessionEndpointsTests(ApiFactory factory, PostgresFixture postgres) : IClassFixture<ApiFactory>
{
    private const string AccountPath = "/api/internal/account";

    private const string Password = "Correct-horse-42";

    private const string NewPassword = "Brand-new-password-9";

    private const string WorkspaceName = "Bianchi Studio";

    private const string WebResetPasswordPage = "http://localhost:4200/reset-password";

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Returns_no_session_with_an_antiforgery_token_when_the_caller_is_anonymous()
    {
        using var client = factory.CreateClient();

        using var response = await AntiforgeryClient.RenewTokenAsync(client);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Returns_the_session_in_the_own_tenant_after_sign_in()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);
        var email = await SignUpConfirmedAsync(client);

        using var login = await PostAsync(client, "login", new { email, password = Password });
        using var session = await AntiforgeryClient.RenewTokenAsync(client);

        login.StatusCode.Should().Be(HttpStatusCode.OK);
        (await login.Content.ReadFromJsonAsync<Login.Response>(TestContext.Current.CancellationToken))
            .Should().Be(new Login.Response(TwoFactorRequired: false));
        session.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await session.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        body.GetProperty("email").GetString().Should().Be(email);
        body.GetProperty("language").GetString().Should().Be("It");
        body.GetProperty("tenant").GetProperty("name").GetString().Should().Be(WorkspaceName);
        body.GetProperty("tenant").GetProperty("role").GetString().Should().Be("Owner");
    }

    [Fact]
    public async Task Answers_in_the_user_language_after_sign_in_whatever_the_browser_language()
    {
        using var client = await SignedInClientAsync();
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en");

        using var response = await PostAsync(client, "request-password-reset", new { email = "not-an-email", app = "Admin" });

        (await ReadProblemAsync(response)).GetProperty("detail").GetString().Should().Be("Uno o più campi non sono validi.");
    }

    [Fact]
    public async Task Rejects_the_antiforgery_token_issued_before_sign_in()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);
        var email = await SignUpConfirmedAsync(client);
        using var login = await PostAsync(client, "login", new { email, password = Password });

        using var response = await PostAsync(client, "logout", new { });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Ends_the_session_on_sign_out()
    {
        using var client = await SignedInClientAsync();

        using var logout = await PostAsync(client, "logout", new { });
        using var session = await AntiforgeryClient.RenewTokenAsync(client);

        logout.StatusCode.Should().Be(HttpStatusCode.NoContent);
        session.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Returns_the_generic_error_when_the_password_is_wrong()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);
        var email = await SignUpConfirmedAsync(client);

        using var response = await PostAsync(client, "login", new { email, password = "Wrong-password-1" });

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await ReadProblemAsync(response)).GetProperty("code").GetString().Should().Be("accounts.invalid_credentials");
    }

    [Fact]
    public async Task Resets_the_password_with_the_values_of_the_emailed_link()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);
        var email = await SignUpConfirmedAsync(client);
        using var request = await PostAsync(client, "request-password-reset", new { email, app = "Admin" });
        var (userId, token) = ReadLink((await _records.QueuedEmailsToAsync(email)).Last().Link);

        using var reset = await PostAsync(client, "reset-password", new { userId, token, newPassword = NewPassword });
        using var login = await PostAsync(client, "login", new { email, password = NewPassword });

        request.StatusCode.Should().Be(HttpStatusCode.NoContent);
        reset.StatusCode.Should().Be(HttpStatusCode.NoContent);
        login.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Returns_the_error_of_the_link_when_the_reset_token_is_not_valid()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);

        using var response = await PostAsync(
            client, "reset-password", new { userId = Guid.CreateVersion7(), token = "not-a-valid-token", newPassword = NewPassword });

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await ReadProblemAsync(response)).GetProperty("code").GetString().Should().Be("accounts.reset_link_invalid");
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, string operation, object body) =>
        client.PostAsJsonAsync($"{AccountPath}/{operation}", body, TestContext.Current.CancellationToken);

    private static async Task<JsonElement> ReadProblemAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

    [Fact]
    public async Task Emails_the_reset_link_of_the_app_the_request_comes_from()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);
        var email = await SignUpConfirmedAsync(client);

        using var request = await PostAsync(client, "request-password-reset", new { email, app = "Web" });
        var link = (await _records.QueuedEmailsToAsync(email)).Last().Link;

        request.StatusCode.Should().Be(HttpStatusCode.NoContent);
        link.GetLeftPart(UriPartial.Path).Should().Be(WebResetPasswordPage);
    }

    private static (Guid UserId, string Token) ReadLink(Uri link)
    {
        var values = link.Fragment.TrimStart('#').Split('&')
            .Select(pair => pair.Split('=', 2))
            .ToDictionary(pair => pair[0], pair => Uri.UnescapeDataString(pair[1]));
        return (Guid.Parse(values["userId"]), values["token"]);
    }

    private async Task<string> SignUpConfirmedAsync(HttpClient client)
    {
        var email = $"{Guid.CreateVersion7():N}@kb-agent.test";
        using var signUp = await PostAsync(client, "sign-up", new { email, password = Password, workspaceName = WorkspaceName, language = "It" });
        var (userId, token) = ReadLink((await _records.QueuedEmailsToAsync(email)).Single().Link);
        using var confirm = await PostAsync(client, "confirm-email", new { userId, token });
        return email;
    }

    private async Task<HttpClient> SignedInClientAsync()
    {
        var client = await AntiforgeryClient.CreateAsync(factory);
        var email = await SignUpConfirmedAsync(client);
        using var login = await PostAsync(client, "login", new { email, password = Password });
        using var session = await AntiforgeryClient.RenewTokenAsync(client);
        return client;
    }
}
