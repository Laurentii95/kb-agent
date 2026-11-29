using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Backend.Testing;
using Xunit;

namespace Backend.Api.Tests.Endpoints.Internal.Profile;

public sealed class ProfileEndpointsTests(ApiFactory factory, PostgresFixture postgres) : IClassFixture<ApiFactory>
{
    private const string SessionPath = "/api/internal/account/session";

    private const string ProfilePath = "/api/internal/profile";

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
        using var client = await SignedInClient.CreateAsync(factory, _records);

        using var update = await client.PutAsJsonAsync(
            ProfilePath, new { language = "It", theme = "Dark" }, TestContext.Current.CancellationToken);
        var profile = await GetJsonAsync(client, ProfilePath);
        var session = await GetJsonAsync(client, SessionPath);

        update.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (profile.GetProperty("language").GetString(), profile.GetProperty("theme").GetString()).Should().Be(("It", "Dark"));
        (session.GetProperty("language").GetString(), session.GetProperty("theme").GetString()).Should().Be(("It", "Dark"));
    }

    [Fact]
    public async Task Enables_two_factor_authentication_with_a_code_of_the_key_just_set_up()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);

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
        using var client = await SignedInClient.CreateAsync(factory, _records);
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
}
