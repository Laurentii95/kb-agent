using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Backend.Api.Endpoints.Common;
using Backend.Testing;
using Microsoft.Net.Http.Headers;
using Xunit;

namespace Backend.Api.Tests.Endpoints.Internal.Account;

public sealed class AccountEndpointsTests(ApiFactory factory, PostgresFixture postgres) : IClassFixture<ApiFactory>
{
    private const string SignUpPath = "/api/internal/account/sign-up";

    private const string ConfirmEmailPath = "/api/internal/account/confirm-email";

    private const string ResendEmailConfirmationPath = "/api/internal/account/resend-email-confirmation";

    private const string Password = "Correct-horse-42";

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Signs_up_and_queues_the_confirmation_email_when_the_request_is_valid()
    {
        using var client = await CreateClientWithAntiforgeryTokenAsync();
        var email = UniqueEmail();

        using var response = await client.PostAsJsonAsync(SignUpPath, SignUpBody(email), TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _records.QueuedEmailsToAsync(email)).Should().ContainSingle()
            .Which.Subject.Should().Be("Conferma il tuo account kb-agent");
    }

    [Fact]
    public async Task Rejects_the_request_without_signing_up_when_the_antiforgery_token_is_missing()
    {
        using var client = factory.CreateClient();
        var email = UniqueEmail();

        using var response = await client.PostAsJsonAsync(SignUpPath, SignUpBody(email), TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await ReadProblemAsync(response)).GetProperty("code").GetString().Should().Be("common.antiforgery_invalid");
        (await _records.QueuedEmailsToAsync(email)).Should().BeEmpty();
    }

    [Fact]
    public async Task Returns_the_invalid_fields_in_the_caller_language_when_the_request_is_invalid()
    {
        using var client = await CreateClientWithAntiforgeryTokenAsync();
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("it");

        using var response = await client.PostAsJsonAsync(
            SignUpPath, SignUpBody("not-an-email"), TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await ReadProblemAsync(response);
        problem.GetProperty("code").GetString().Should().Be("common.validation_failed");
        problem.GetProperty("errors").GetProperty("email")[0].GetString()
            .Should().Be("Inserisci un indirizzo email valido di al massimo 256 caratteri.");
    }

    [Fact]
    public async Task Returns_a_malformed_request_problem_when_the_language_is_sent_as_a_number()
    {
        using var client = await CreateClientWithAntiforgeryTokenAsync();

        using var response = await client.PostAsJsonAsync(
            SignUpPath,
            new { email = UniqueEmail(), password = Password, workspaceName = "Workspace", language = 2 },
            TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ReadProblemAsync(response)).GetProperty("code").GetString().Should().Be("common.request_invalid");
    }

    [Fact]
    public async Task Confirms_the_email_address_with_the_values_of_the_confirmation_link()
    {
        using var client = await CreateClientWithAntiforgeryTokenAsync();
        var email = UniqueEmail();
        using var signUp = await client.PostAsJsonAsync(SignUpPath, SignUpBody(email), TestContext.Current.CancellationToken);
        var link = (await _records.QueuedEmailsToAsync(email)).Single().Link;

        using var response = await client.PostAsJsonAsync(
            ConfirmEmailPath, ConfirmEmailBody(link), TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Returns_the_error_of_the_link_when_the_confirmation_token_is_not_valid()
    {
        using var client = await CreateClientWithAntiforgeryTokenAsync();

        using var response = await client.PostAsJsonAsync(
            ConfirmEmailPath, new { userId = Guid.CreateVersion7(), token = "not-a-valid-token" },
            TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await ReadProblemAsync(response)).GetProperty("code").GetString().Should().Be("accounts.confirmation_link_invalid");
    }

    [Fact]
    public async Task Answers_no_content_when_the_email_confirmation_is_requested_again()
    {
        using var client = await CreateClientWithAntiforgeryTokenAsync();

        using var response = await client.PostAsJsonAsync(
            ResendEmailConfirmationPath, new { email = UniqueEmail() }, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    private static string UniqueEmail() => $"{Guid.CreateVersion7():N}@kb-agent.test";

    private static object SignUpBody(string email) =>
        new { email, password = Password, workspaceName = "Rossi Consulting", language = "It" };

    private static object ConfirmEmailBody(Uri link)
    {
        var values = link.Fragment.TrimStart('#').Split('&')
            .Select(pair => pair.Split('=', 2))
            .ToDictionary(pair => pair[0], pair => Uri.UnescapeDataString(pair[1]));
        return new { userId = values["userId"], token = values["token"] };
    }

    private static async Task<JsonElement> ReadProblemAsync(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).RootElement.Clone();

    private async Task<HttpClient> CreateClientWithAntiforgeryTokenAsync()
    {
        var client = factory.CreateClient();
        using var response = await client.GetAsync("/api/internal/info", TestContext.Current.CancellationToken);
        var token = SetCookieHeaderValue.ParseList(response.Headers.GetValues(HeaderNames.SetCookie).ToList())
            .Single(cookie => cookie.Name == AntiforgeryFilter.TokenCookieName).Value.Value
            ?? throw new InvalidOperationException("The antiforgery cookie has no value.");
        client.DefaultRequestHeaders.Add(AntiforgeryFilter.HeaderName, token);
        return client;
    }
}
