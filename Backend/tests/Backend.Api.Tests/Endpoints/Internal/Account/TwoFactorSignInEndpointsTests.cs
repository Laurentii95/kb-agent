using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Backend.Api.Endpoints.Internal.Account;
using Backend.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Backend.Api.Tests.Endpoints.Internal.Account;

public sealed class TwoFactorSignInEndpointsTests(ApiFactory factory, PostgresFixture postgres) : IClassFixture<ApiFactory>
{
    private const string AccountPath = "/api/internal/account";

    private const string Password = "Correct-horse-42";

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Signs_in_with_an_authenticator_code_after_the_password()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);
        var (email, secrets) = await SignUpWithTwoFactorAsync(client);

        using var login = await PostAsync(client, "login", new { email, password = Password });
        using var pending = await AntiforgeryClient.RenewTokenAsync(client);
        using var code = await PostAsync(client, "login/authenticator-code", new { code = secrets.CurrentCode });
        using var session = await AntiforgeryClient.RenewTokenAsync(client);

        (await login.Content.ReadFromJsonAsync<Login.Response>(TestContext.Current.CancellationToken))
            .Should().Be(new Login.Response(TwoFactorRequired: true));
        pending.StatusCode.Should().Be(HttpStatusCode.NoContent);
        code.StatusCode.Should().Be(HttpStatusCode.NoContent);
        session.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Signs_in_with_a_recovery_code_after_the_password()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);
        var (email, secrets) = await SignUpWithTwoFactorAsync(client);

        using var login = await PostAsync(client, "login", new { email, password = Password });
        using var code = await PostAsync(client, "login/recovery-code", new { recoveryCode = secrets.RecoveryCodes[0] });
        using var session = await AntiforgeryClient.RenewTokenAsync(client);

        code.StatusCode.Should().Be(HttpStatusCode.NoContent);
        session.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Answers_the_error_of_a_wrong_authenticator_code()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);
        var (email, _) = await SignUpWithTwoFactorAsync(client);

        using var login = await PostAsync(client, "login", new { email, password = Password });
        using var code = await PostAsync(client, "login/authenticator-code", new { code = TotpCode.Wrong });

        code.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await ReadProblemAsync(code)).GetProperty("code").GetString().Should().Be("accounts.two_factor_code_invalid");
    }

    [Fact]
    public async Task Answers_that_the_step_expired_when_the_password_was_not_verified_first()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);

        using var code = await PostAsync(client, "login/recovery-code", new { recoveryCode = "AAAAA-AAAAA" });

        code.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await ReadProblemAsync(code)).GetProperty("code").GetString().Should().Be("accounts.two_factor_step_expired");
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, string operation, object body) =>
        client.PostAsJsonAsync($"{AccountPath}/{operation}", body, TestContext.Current.CancellationToken);

    private static async Task<JsonElement> ReadProblemAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

    private async Task<(string Email, TwoFactorSecrets Secrets)> SignUpWithTwoFactorAsync(HttpClient client)
    {
        var email = $"{Guid.CreateVersion7():N}@kb-agent.test";
        using var signUp = await PostAsync(client, "sign-up", new { email, password = Password, workspaceName = "Workspace", language = "En" });
        var link = (await _records.QueuedEmailsToAsync(email)).Single().Link;
        var values = link.Fragment.TrimStart('#').Split('&')
            .Select(pair => pair.Split('=', 2))
            .ToDictionary(pair => pair[0], pair => Uri.UnescapeDataString(pair[1]));
        var userId = Guid.Parse(values["userId"]);
        using var confirm = await PostAsync(client, "confirm-email", new { userId, token = values["token"] });
        await using var scope = factory.Services.CreateAsyncScope();
        return (email, await TwoFactorSecrets.EnableAsync(scope.ServiceProvider, userId));
    }
}
