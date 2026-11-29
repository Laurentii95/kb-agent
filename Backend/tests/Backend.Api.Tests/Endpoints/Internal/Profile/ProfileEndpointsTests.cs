using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Backend.Testing;
using Xunit;

namespace Backend.Api.Tests.Endpoints.Internal.Profile;

public sealed class ProfileEndpointsTests(ApiFactory factory, PostgresFixture postgres) : IClassFixture<ApiFactory>
{
    private const string AccountPath = "/api/internal/account";

    private const string ProfilePath = "/api/internal/profile";

    private const string Password = "Correct-horse-42";

    private const int RecoveryCodeCount = 10;

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Answers_unauthorized_when_the_caller_is_anonymous()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);

        using var profile = await client.GetAsync(ProfilePath, TestContext.Current.CancellationToken);

        profile.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Saves_the_preferences_and_shows_them_in_the_profile_and_in_the_session()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);
        await SignInAsync(client);

        using var update = await client.PutAsJsonAsync(
            ProfilePath, new { language = "It", theme = "Dark" }, TestContext.Current.CancellationToken);
        var profile = await GetJsonAsync(client, ProfilePath);
        var session = await GetJsonAsync(client, $"{AccountPath}/session");

        update.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (profile.GetProperty("language").GetString(), profile.GetProperty("theme").GetString()).Should().Be(("It", "Dark"));
        (session.GetProperty("language").GetString(), session.GetProperty("theme").GetString()).Should().Be(("It", "Dark"));
    }

    [Fact]
    public async Task Enables_two_factor_authentication_with_a_code_of_the_key_just_set_up()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);
        await SignInAsync(client);

        using var setup = await PostAsync(client, $"{ProfilePath}/two-factor/setup", new { });
        var key = (await ReadJsonAsync(setup)).GetProperty("key").GetString() ?? string.Empty;
        using var enable = await PostAsync(client, $"{ProfilePath}/two-factor/enable", new { code = TotpCode.Current(key) });
        var profile = await GetJsonAsync(client, ProfilePath);

        (await ReadJsonAsync(enable)).GetProperty("recoveryCodes").GetArrayLength().Should().Be(RecoveryCodeCount);
        profile.GetProperty("twoFactorEnabled").GetBoolean().Should().BeTrue();
        profile.GetProperty("recoveryCodesLeft").GetInt32().Should().Be(RecoveryCodeCount);
    }

    [Fact]
    public async Task Answers_the_error_of_a_wrong_password_when_disabling_two_factor_authentication()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);
        await SignInAsync(client);
        using var setup = await PostAsync(client, $"{ProfilePath}/two-factor/setup", new { });
        var key = (await ReadJsonAsync(setup)).GetProperty("key").GetString() ?? string.Empty;
        using var enable = await PostAsync(client, $"{ProfilePath}/two-factor/enable", new { code = TotpCode.Current(key) });

        using var disable = await PostAsync(client, $"{ProfilePath}/two-factor/disable", new { password = "Wrong-horse-42" });

        disable.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await ReadJsonAsync(disable)).GetProperty("code").GetString().Should().Be("accounts.password_incorrect");
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, string path, object body) =>
        client.PostAsJsonAsync(path, body, TestContext.Current.CancellationToken);

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

    private static async Task<JsonElement> GetJsonAsync(HttpClient client, string path) =>
        await client.GetFromJsonAsync<JsonElement>(path, TestContext.Current.CancellationToken);

    private async Task SignInAsync(HttpClient client)
    {
        var email = $"{Guid.CreateVersion7():N}@kb-agent.test";
        using var signUp = await PostAsync(client, $"{AccountPath}/sign-up", new { email, password = Password, workspaceName = "Workspace", language = "En" });
        var link = (await _records.QueuedEmailsToAsync(email)).Single().Link;
        var values = link.Fragment.TrimStart('#').Split('&')
            .Select(pair => pair.Split('=', 2))
            .ToDictionary(pair => pair[0], pair => Uri.UnescapeDataString(pair[1]));
        using var confirm = await PostAsync(client, $"{AccountPath}/confirm-email", new { userId = values["userId"], token = values["token"] });
        using var login = await PostAsync(client, $"{AccountPath}/login", new { email, password = Password });
        using var session = await AntiforgeryClient.RenewTokenAsync(client);
    }
}
