using System.Net;
using System.Text.Json.Nodes;
using AwesomeAssertions;
using Backend.Application.Llm;
using Backend.Infrastructure.Llm;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WireMock.RequestBuilders;
using WireMock;
using WireMock.ResponseBuilders;
using WireMock.Server;
using Xunit;

namespace Backend.Infrastructure.Tests.Llm;

public sealed class OpenAILlmClientTests : IDisposable
{
    private const string ApiKey = "sk-proj-tenant-key-1234";

    private const string AuthorizationHeader = "Authorization";

    private const string VersionPath = "/v1";

    private const string ModelsPath = "/v1/models";

    private const string ChatCompletionsPath = "/v1/chat/completions";

    private const string ProviderModelId = "gpt-test-fast";

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    private static readonly TimeSpan ShortTimeout = TimeSpan.FromMilliseconds(500);

    private readonly WireMockServer _server = WireMockServer.Start();

    private readonly ServiceProvider _services = new ServiceCollection().AddHttpClient().BuildServiceProvider();

    public void Dispose()
    {
        _server.Stop();
        _services.Dispose();
    }

    [Fact]
    public async Task Accepts_a_key_the_provider_lists_the_models_with()
    {
        AnswerModels(HttpStatusCode.OK, """{"object":"list","data":[]}""");

        var check = await CheckKeyAsync();

        check.Should().Be(LlmKeyCheck.Valid);
        AuthorizationOf(_server.LogEntries.Should().ContainSingle().Subject.RequestMessage!).Should().Equal($"Bearer {ApiKey}");
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "invalid_api_key")]
    [InlineData(HttpStatusCode.Forbidden, "unsupported_country_region_territory")]
    public async Task Rejects_a_key_the_provider_refuses(HttpStatusCode status, string errorCode)
    {
        AnswerModels(status, $$$"""{"error":{"message":"refused","type":"invalid_request_error","param":null,"code":"{{{errorCode}}}"}}""");

        var check = await CheckKeyAsync();

        check.Should().Be(LlmKeyCheck.Rejected);
    }

    [Fact]
    public async Task Reports_the_provider_unavailable_when_it_fails()
    {
        AnswerModels(HttpStatusCode.InternalServerError, """{"error":{"message":"boom","type":"server_error","param":null,"code":null}}""");

        var check = await CheckKeyAsync();

        check.Should().Be(LlmKeyCheck.Unavailable);
    }

    [Fact]
    public async Task Reports_the_provider_unavailable_when_it_does_not_answer_in_time()
    {
        _server.Given(Request.Create().WithPath(ModelsPath).UsingGet())
            .RespondWith(Response.Create().WithStatusCode(HttpStatusCode.OK).WithDelay(ShortTimeout * 4));

        var check = await CheckKeyAsync(ShortTimeout);

        check.Should().Be(LlmKeyCheck.Unavailable);
    }

    [Fact]
    public async Task Reports_the_provider_unavailable_when_it_cannot_be_reached()
    {
        _server.Stop();

        var check = await CheckKeyAsync();

        check.Should().Be(LlmKeyCheck.Unavailable);
    }

    [Fact]
    public async Task Sends_the_conversation_with_the_key_the_model_the_output_limit_and_the_user_id_without_storing_it()
    {
        var userId = Guid.CreateVersion7();
        AnswerChatCompletions("""{"prompt_tokens":10,"completion_tokens":2,"total_tokens":12}""");

        var response = await SendAsync(userId);

        response.Text.Should().Be("Hello");
        response.Usage.Should().BeEquivalentTo(new { InputTokenCount = 10, OutputTokenCount = 2 });
        var request = _server.LogEntries.Should().ContainSingle().Subject.RequestMessage!;
        AuthorizationOf(request).Should().Equal($"Bearer {ApiKey}");
        var body = JsonNode.Parse(request.Body!)!;
        body["model"]!.GetValue<string>().Should().Be(ProviderModelId);
        body["safety_identifier"]!.GetValue<string>().Should().Be(userId.ToString());
        body["max_completion_tokens"]!.GetValue<int>().Should().Be(100);
        body["store"]!.GetValue<bool>().Should().BeFalse();
        body["messages"]!.ToJsonString().Should().Contain("Hi");
    }

    [Fact]
    public async Task Reports_the_tokens_read_from_the_prompt_cache_and_none_written_to_it()
    {
        AnswerChatCompletions("""
            {"prompt_tokens":1010,"completion_tokens":2,"total_tokens":1012,"prompt_tokens_details":{"cached_tokens":700}}
            """);

        var response = await SendAsync(Guid.CreateVersion7());

        response.Usage.Should().BeEquivalentTo(new { InputTokenCount = 1010, OutputTokenCount = 2, CachedInputTokenCount = 700 });
        response.Usage?.AdditionalCounts.Should().Contain(LlmUsageCounts.CacheWriteInputTokens, 0);
    }

    private static IEnumerable<string> AuthorizationOf(IRequestMessage request) =>
        request.Headers!.Single(header => header.Key.Equals(AuthorizationHeader, StringComparison.OrdinalIgnoreCase)).Value;

    private void AnswerModels(HttpStatusCode status, string body) =>
        _server.Given(Request.Create().WithPath(ModelsPath).UsingGet())
            .RespondWith(Response.Create().WithStatusCode(status).WithHeader("Content-Type", "application/json").WithBody(body));

    private void AnswerChatCompletions(string usage) =>
        _server.Given(Request.Create().WithPath(ChatCompletionsPath).UsingPost())
            .RespondWith(Response.Create().WithHeader("Content-Type", "application/json").WithBody($$"""
                {"id":"chatcmpl-1","object":"chat.completion","created":1,"model":"{{ProviderModelId}}",
                 "choices":[{"index":0,"message":{"role":"assistant","content":"Hello"},"finish_reason":"stop"}],
                 "usage":{{usage}}}
                """));

    private Task<LlmKeyCheck> CheckKeyAsync(TimeSpan? timeout = null) =>
        CreateClient(timeout).CheckKeyAsync(ApiKey, TestContext.Current.CancellationToken);

    private Task<ChatResponse> SendAsync(Guid userId) =>
        CreateClient().GetResponseAsync(
            new LlmProviderRequest(ApiKey, ProviderModelId, MaxOutputTokens: 100, userId),
            [new ChatMessage(ChatRole.User, "Hi")],
            new ChatOptions { MaxOutputTokens = 100 },
            TestContext.Current.CancellationToken);

    private OpenAILlmClient CreateClient(TimeSpan? timeout = null) =>
        new(
            _services.GetRequiredService<IHttpClientFactory>(),
            Options.Create(new OpenAIOptions { BaseUrl = _server.Url + VersionPath, MaxRetries = 0, Timeout = timeout ?? Timeout }));
}
