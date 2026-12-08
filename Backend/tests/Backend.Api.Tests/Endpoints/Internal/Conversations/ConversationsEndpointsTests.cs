using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using Backend.Testing;
using Xunit;

namespace Backend.Api.Tests.Endpoints.Internal.Conversations;

public sealed class ConversationsEndpointsTests(ApiFactory factory, PostgresFixture postgres) : IClassFixture<ApiFactory>
{
    private const string ConversationsPath = "/api/internal/conversations";

    private readonly DatabaseRecords _records = new(postgres);

    [Fact]
    public async Task Answers_unauthorized_when_the_caller_is_anonymous()
    {
        using var client = await AntiforgeryClient.CreateAsync(factory);

        using var start = await PostAsync(client, ConversationsPath, new { question = "How long?" });

        start.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Starts_continues_reads_searches_and_deletes_a_conversation()
    {
        using var client = await CreateClientWithModelAsync();
        factory.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("Ninety days."));
        factory.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("By registered letter."));

        using var start = await PostAsync(client, ConversationsPath, new { question = "How long is the notice?" });
        var started = await ReadJsonAsync(start);
        var path = $"{ConversationsPath}/{started.GetProperty("conversationId").GetString()}";
        using var ask = await PostAsync(client, $"{path}/ask", new { question = "How is it sent?" });
        var read = await client.GetFromJsonAsync<JsonElement>(start.Headers.Location, TestContext.Current.CancellationToken);
        var found = await ReadJsonAsync(await PostAsync(client, $"{ConversationsPath}/search?sort=UpdatedAtDesc", new { search = "notice" }));
        using var delete = await client.DeleteAsync(path, TestContext.Current.CancellationToken);
        using var readDeleted = await client.GetAsync(path, TestContext.Current.CancellationToken);

        start.StatusCode.Should().Be(HttpStatusCode.Created);
        started.GetProperty("answer").GetProperty("content").GetString().Should().Be("Ninety days.");
        started.GetProperty("modelId").GetString().Should().Be("claude-haiku-5-5");
        read.GetProperty("modelId").GetString().Should().Be("claude-haiku-5-5");
        ask.StatusCode.Should().Be(HttpStatusCode.OK);
        read.GetProperty("messages").EnumerateArray()
            .Select(message => (message.GetProperty("role").GetString(), message.GetProperty("content").GetString()))
            .Should().Equal(
                ("User", "How long is the notice?"), ("Assistant", "Ninety days."),
                ("User", "How is it sent?"), ("Assistant", "By registered letter."));
        found.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("title").GetString())
            .Should().Equal("How long is the notice?");
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
        readDeleted.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Asks_to_confirm_the_cost_then_answers_the_confirmed_question()
    {
        using var client = await CreateClientWithModelAsync();
        factory.LlmClient.Replies.Enqueue(_ => FakeLlmClient.ToolCall("flagExpensiveRequest", "{}"));
        factory.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("A summary."));

        using var start = await PostAsync(client, ConversationsPath, new { question = "Summarize all the documents." });
        var confirmation = await ReadJsonAsync(start);
        using var confirmed = await PostAsync(client, ConversationsPath, new
        {
            question = "Summarize all the documents.",
            confirmedAgentRequestId = confirmation.GetProperty("agentRequestId").GetGuid(),
        });

        start.StatusCode.Should().Be(HttpStatusCode.Accepted);
        confirmation.GetProperty("reason").GetString().Should().Be("ExpensiveRequest");
        confirmation.GetProperty("estimatedCostUsd").GetDecimal().Should().BePositive();
        confirmed.StatusCode.Should().Be(HttpStatusCode.Created);
        (await ReadJsonAsync(confirmed)).GetProperty("answer").GetProperty("content").GetString().Should().Be("A summary.");
    }

    [Fact]
    public async Task Answers_not_found_with_the_error_code_for_a_confirmation_of_no_paused_request()
    {
        using var client = await CreateClientWithModelAsync();

        using var start = await PostAsync(
            client, ConversationsPath, new { question = "How long?", confirmedAgentRequestId = Guid.CreateVersion7() });

        start.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ReadJsonAsync(start)).GetProperty("code").GetString().Should().Be("agent.confirmation_not_found");
    }

    [Fact]
    public async Task Answers_not_found_with_the_error_code_for_a_conversation_the_caller_cannot_see()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);

        using var read = await client.GetAsync($"{ConversationsPath}/{Guid.CreateVersion7()}", TestContext.Current.CancellationToken);

        read.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await ReadJsonAsync(read)).GetProperty("code").GetString().Should().Be("conversations.not_found");
    }

    [Fact]
    public async Task Answers_unprocessable_when_the_tenant_has_no_usable_model()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);

        using var start = await PostAsync(client, ConversationsPath, new { question = "How long?" });

        start.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await ReadJsonAsync(start)).GetProperty("code").GetString().Should().Be("agent.model_unavailable");
    }

    [Fact]
    public async Task Answers_unprocessable_when_the_chosen_model_is_not_usable()
    {
        using var client = await CreateClientWithModelAsync();

        using var start = await PostAsync(client, ConversationsPath, new { question = "How long?", modelId = "not-in-the-catalog" });

        start.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await ReadJsonAsync(start)).GetProperty("code").GetString().Should().Be("agent.model_unavailable");
    }

    [Fact]
    public async Task Refuses_a_question_in_the_user_language_once_the_tenant_reached_its_usage_limit()
    {
        using var client = await CreateClientWithModelAsync();
        using var limit = await client.PutAsJsonAsync(
            "/api/internal/admin/usage-limit", new { monthlyLimitUsd = 0m }, TestContext.Current.CancellationToken);

        using var start = await PostAsync(client, ConversationsPath, new { question = "How long?" });
        var problem = await ReadJsonAsync(start);

        start.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        problem.GetProperty("code").GetString().Should().Be("agent.usage_limit_reached");
        problem.GetProperty("detail").GetString().Should().StartWith("The agent cannot answer: the workspace reached its monthly spending limit");
    }

    [Fact]
    public async Task Reports_a_blank_question_as_an_invalid_field()
    {
        using var client = await SignedInClient.CreateAsync(factory, _records);

        using var start = await PostAsync(client, ConversationsPath, new { question = "  " });

        start.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ReadJsonAsync(start)).GetProperty("code").GetString().Should().Be("common.validation_failed");
    }

    private async Task<HttpClient> CreateClientWithModelAsync()
    {
        var client = await SignedInClient.CreateAsync(factory, _records);
        using var setKey = await client.PutAsJsonAsync(
            "/api/internal/admin/llm-settings/provider-keys/Anthropic", new { apiKey = "sk-ant-api-key-wxyz", paidTierConfirmed = false }, TestContext.Current.CancellationToken);
        using var update = await client.PutAsJsonAsync(
            "/api/internal/admin/llm-settings", new { enabledModelIds = new[] { "claude-haiku-5-5" }, defaultModelId = "claude-haiku-5-5" }, TestContext.Current.CancellationToken);
        return client;
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, string path, object body) =>
        client.PostAsJsonAsync(path, body, TestContext.Current.CancellationToken);

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
}
