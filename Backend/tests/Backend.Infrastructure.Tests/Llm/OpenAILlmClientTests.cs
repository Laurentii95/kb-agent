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

    private const string ResponsesPath = "/v1/responses";

    private const string ProviderModelId = "gpt-test-fast";

    private const string TextOutput =
        """
        {"type":"message","id":"msg_1","status":"completed","role":"assistant","content":[{"type":"output_text","text":"Hello","annotations":[]}]}
        """;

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
        AnswerResponses("""{"input_tokens":10,"output_tokens":2,"total_tokens":12}""");

        var response = await SendAsync(userId);

        response.Text.Should().Be("Hello");
        response.Usage.Should().BeEquivalentTo(new { InputTokenCount = 10, OutputTokenCount = 2 });
        var request = _server.LogEntries.Should().ContainSingle().Subject.RequestMessage!;
        AuthorizationOf(request).Should().Equal($"Bearer {ApiKey}");
        var body = JsonNode.Parse(request.Body!)!;
        body["model"]!.GetValue<string>().Should().Be(ProviderModelId);
        body["safety_identifier"]!.GetValue<string>().Should().Be(userId.ToString());
        body["max_output_tokens"]!.GetValue<int>().Should().Be(100);
        body["store"]!.GetValue<bool>().Should().BeFalse();
        body["input"]!.ToJsonString().Should().Contain("Hi");
    }

    [Fact]
    public async Task Reports_the_tokens_read_from_and_written_to_the_prompt_cache()
    {
        AnswerResponses("""
            {"input_tokens":1010,"output_tokens":2,"total_tokens":1012,"input_tokens_details":{"cached_tokens":700,"cache_write_tokens":300}}
            """);

        var response = await SendAsync(Guid.CreateVersion7());

        response.Usage.Should().BeEquivalentTo(new { InputTokenCount = 1010, OutputTokenCount = 2, CachedInputTokenCount = 700 });
        response.Usage?.AdditionalCounts.Should().Contain(LlmUsageCounts.CacheWriteInputTokens, 300);
    }

    [Fact]
    public async Task Sends_back_the_encrypted_reasoning_with_the_tool_results()
    {
        AnswerResponses(
            """{"input_tokens":10,"output_tokens":2,"total_tokens":12}""",
            """
            {"type":"reasoning","id":"rs_1","summary":[],"encrypted_content":"encrypted-reasoning"},
            {"type":"function_call","id":"fc_1","call_id":"call_1","name":"search","arguments":"{}","status":"completed"}
            """);
        List<ChatMessage> messages = [new(ChatRole.User, "Hi")];
        var first = await SendAsync(Guid.CreateVersion7(), messages);
        messages.AddRange(first.Messages);
        messages.Add(new ChatMessage(ChatRole.Tool, [new FunctionResultContent("call_1", "Found")]));

        await SendAsync(Guid.CreateVersion7(), messages);

        var requests = _server.LogEntries.Select(entry => JsonNode.Parse(entry.RequestMessage!.Body!)!).ToList();
        requests.Should().HaveCount(2);
        requests[0]["include"]!.AsArray().Select(item => item!.GetValue<string>()).Should().Equal("reasoning.encrypted_content");
        var input = requests[1]["input"]!.AsArray();
        input.Select(item => item!["type"]!.GetValue<string>())
            .Should().Equal("message", "reasoning", "function_call", "function_call_output");
        input[1]!["encrypted_content"]!.GetValue<string>().Should().Be("encrypted-reasoning");
    }

    private static IEnumerable<string> AuthorizationOf(IRequestMessage request) =>
        request.Headers!.Single(header => header.Key.Equals(AuthorizationHeader, StringComparison.OrdinalIgnoreCase)).Value;

    private void AnswerModels(HttpStatusCode status, string body) =>
        _server.Given(Request.Create().WithPath(ModelsPath).UsingGet())
            .RespondWith(Response.Create().WithStatusCode(status).WithHeader("Content-Type", "application/json").WithBody(body));

    private void AnswerResponses(string usage, string output = TextOutput) =>
        _server.Given(Request.Create().WithPath(ResponsesPath).UsingPost())
            .RespondWith(Response.Create().WithHeader("Content-Type", "application/json").WithBody($$"""
                {"id":"resp_1","object":"response","created_at":1,"status":"completed","model":"{{ProviderModelId}}",
                 "output":[{{output}}],"parallel_tool_calls":true,"tool_choice":"auto","tools":[],
                 "usage":{{usage}}}
                """));

    private Task<LlmKeyCheck> CheckKeyAsync(TimeSpan? timeout = null) =>
        CreateClient(timeout).CheckKeyAsync(ApiKey, TestContext.Current.CancellationToken);

    private Task<ChatResponse> SendAsync(Guid userId, IReadOnlyList<ChatMessage>? messages = null) =>
        CreateClient().GetResponseAsync(
            new LlmProviderRequest(ApiKey, ProviderModelId, MaxOutputTokens: 100, userId),
            messages ?? [new ChatMessage(ChatRole.User, "Hi")],
            new ChatOptions { MaxOutputTokens = 100 },
            TestContext.Current.CancellationToken);

    private OpenAILlmClient CreateClient(TimeSpan? timeout = null) =>
        new(
            _services.GetRequiredService<IHttpClientFactory>(),
            Options.Create(new OpenAIOptions { BaseUrl = _server.Url + VersionPath, MaxRetries = 0, Timeout = timeout ?? Timeout }));
}
