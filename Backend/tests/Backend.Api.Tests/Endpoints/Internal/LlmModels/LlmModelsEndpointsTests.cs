using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Backend.Testing;
using Xunit;

namespace Backend.Api.Tests.Endpoints.Internal.LlmModels;

public sealed class LlmModelsEndpointsTests(ApiFactory factory, PostgresFixture postgres) : IClassFixture<ApiFactory>
{
    private const string SearchPath = "/api/internal/llm-models/search";

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Answers_unauthorized_when_the_caller_is_anonymous()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);

        using var search = await client.PostAsync(SearchPath, content: null, TestContext.Current.CancellationToken);

        search.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Returns_the_models_the_caller_can_use_with_the_default_one()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);
        using var setKey = await client.PutAsJsonAsync(
            "/api/internal/admin/llm-settings/provider-keys/Anthropic", new { apiKey = "sk-ant-api-key-wxyz", paidTierConfirmed = false }, TestContext.Current.CancellationToken);
        using var update = await client.PutAsJsonAsync(
            "/api/internal/admin/llm-settings", new { enabledModelIds = new[] { "claude-haiku-5-5" }, defaultModelId = "claude-haiku-5-5" }, TestContext.Current.CancellationToken);

        using var search = await client.PostAsync($"{SearchPath}?sort=CategoryAsc", content: null, TestContext.Current.CancellationToken);
        var found = await search.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        search.StatusCode.Should().Be(HttpStatusCode.OK);
        found.GetProperty("items").EnumerateArray()
            .Select(item => (item.GetProperty("id").GetString(), item.GetProperty("category").GetString(), item.GetProperty("isDefault").GetBoolean()))
            .Should().Equal(("claude-haiku-5-5", "Fast", true));
    }

    [Fact]
    public async Task Reports_an_invalid_limit_as_an_invalid_field()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);

        using var search = await client.PostAsync($"{SearchPath}?limit=0", content: null, TestContext.Current.CancellationToken);

        search.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await search.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken))
            .GetProperty("code").GetString().Should().Be("common.validation_failed");
    }
}
