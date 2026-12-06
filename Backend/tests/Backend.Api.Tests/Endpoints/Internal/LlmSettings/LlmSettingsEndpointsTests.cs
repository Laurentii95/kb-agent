using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Backend.Application.Llm;
using Backend.Domain.Tenants;
using Backend.Testing;
using Xunit;

namespace Backend.Api.Tests.Endpoints.Internal.LlmSettings;

public sealed class LlmSettingsEndpointsTests(ApiFactory factory, PostgresFixture postgres) : IClassFixture<ApiFactory>
{
    private const string SettingsPath = "/api/internal/admin/llm-settings";

    private const string AnthropicKeyPath = $"{SettingsPath}/provider-keys/Anthropic";

    private const string GeminiKeyPath = $"{SettingsPath}/provider-keys/Gemini";

    private const string ApiKey = "sk-ant-api-key-wxyz";

    /// <summary>A model of the catalog of the API configuration.</summary>
    private const string CatalogModel = "claude-haiku-5-5";

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Answers_unauthorized_when_the_caller_is_anonymous()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);

        using var read = await client.GetAsync(SettingsPath, TestContext.Current.CancellationToken);

        read.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Sets_a_key_chooses_the_default_model_and_reads_the_settings_without_the_key()
    {
        factory.LlmClient.KeyCheck = LlmKeyCheck.Valid;
        using var client = await SignedInClient.CreateAsync(factory, _records);

        using var setKey = await client.PutAsJsonAsync(AnthropicKeyPath, new { apiKey = ApiKey, paidTierConfirmed = false }, TestContext.Current.CancellationToken);
        using var update = await client.PutAsJsonAsync(
            SettingsPath, new { enabledModelIds = new[] { CatalogModel }, defaultModelId = CatalogModel }, TestContext.Current.CancellationToken);
        using var read = await client.GetAsync(SettingsPath, TestContext.Current.CancellationToken);
        var body = await read.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var settings = JsonDocument.Parse(body).RootElement;

        (setKey.StatusCode, update.StatusCode, read.StatusCode)
            .Should().Be((HttpStatusCode.NoContent, HttpStatusCode.NoContent, HttpStatusCode.OK));
        settings.GetProperty("defaultModelId").GetString().Should().Be(CatalogModel);
        settings.GetProperty("enabledModelIds").EnumerateArray().Select(modelId => modelId.GetString()).Should().Equal(CatalogModel);
        settings.GetProperty("providerKeys")[0].GetProperty("keySuffix").GetString().Should().Be("wxyz");
        body.Should().NotContain(ApiKey);
    }

    [Fact]
    public async Task Reports_a_key_rejected_by_the_provider_on_the_key_field()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);
        factory.LlmClient.KeyCheck = LlmKeyCheck.Rejected;

        using var setKey = await client.PutAsJsonAsync(AnthropicKeyPath, new { apiKey = ApiKey, paidTierConfirmed = false }, TestContext.Current.CancellationToken);
        var problem = await setKey.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        factory.LlmClient.KeyCheck = LlmKeyCheck.Valid;

        setKey.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        problem.GetProperty("errors").EnumerateObject().Select(field => field.Name).Should().Equal("apiKey");
    }

    [Fact]
    public async Task Reports_a_gemini_key_without_the_paid_tier_confirmation_on_the_confirmation_field()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);

        using var setKey = await client.PutAsJsonAsync(
            GeminiKeyPath, new { apiKey = ApiKey, paidTierConfirmed = false }, TestContext.Current.CancellationToken);
        var problem = await setKey.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        setKey.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        problem.GetProperty("errors").EnumerateObject().Select(field => field.Name).Should().Equal("paidTierConfirmed");
    }

    [Fact]
    public async Task Reports_a_default_model_that_is_not_enabled_on_the_default_model_field()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);

        using var update = await client.PutAsJsonAsync(
            SettingsPath, new { enabledModelIds = Array.Empty<string>(), defaultModelId = CatalogModel }, TestContext.Current.CancellationToken);
        var problem = await update.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        update.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        problem.GetProperty("errors").EnumerateObject().Select(field => field.Name).Should().Equal("defaultModelId");
    }

    [Fact]
    public async Task Answers_not_found_with_the_error_code_when_removing_a_missing_key()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);

        using var remove = await client.DeleteAsync(AnthropicKeyPath, TestContext.Current.CancellationToken);

        remove.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await remove.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken))
            .GetProperty("code").GetString().Should().Be("llm.key_not_found");
    }

    [Fact]
    public async Task Lets_an_administrator_read_the_settings_but_not_set_a_key()
    {
        using var client = await SignedInClient.CreateAsync(
            factory, _records, userId => postgres.ChangeRoleAsync(userId, TenantRole.Admin));

        using var read = await client.GetAsync(SettingsPath, TestContext.Current.CancellationToken);
        using var setKey = await client.PutAsJsonAsync(AnthropicKeyPath, new { apiKey = ApiKey, paidTierConfirmed = false }, TestContext.Current.CancellationToken);

        (read.StatusCode, setKey.StatusCode).Should().Be((HttpStatusCode.OK, HttpStatusCode.Forbidden));
    }

    [Fact]
    public async Task Answers_forbidden_when_the_caller_is_a_member()
    {
        using var client = await SignedInClient.CreateAsync(
            factory, _records, userId => postgres.ChangeRoleAsync(userId, TenantRole.Member));

        using var read = await client.GetAsync(SettingsPath, TestContext.Current.CancellationToken);

        read.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
