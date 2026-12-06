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

public sealed class AnthropicLlmClientTests : IDisposable
{
    private const string ApiKey = "sk-ant-tenant-key-1234";

    private const string AuthorizationHeader = "Authorization";

    private const string ModelsPath = "/v1/models";

    private const string MessagesPath = "/v1/messages";

    private const string ProviderModelId = "claude-test-fast";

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
        AnswerModels(HttpStatusCode.OK, """{"data":[],"has_more":false,"first_id":null,"last_id":null}""");

        var check = await CheckKeyAsync();

        check.Should().Be(LlmKeyCheck.Valid);
        AuthorizationOf(_server.LogEntries.Should().ContainSingle().Subject.RequestMessage!).Should().Equal($"Bearer {ApiKey}");
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "authentication_error")]
    [InlineData(HttpStatusCode.Forbidden, "permission_error")]
    public async Task Rejects_a_key_the_provider_refuses(HttpStatusCode status, string errorType)
    {
        AnswerModels(status, $$$"""{"type":"error","error":{"type":"{{{errorType}}}","message":"invalid x-api-key"}}""");

        var check = await CheckKeyAsync();

        check.Should().Be(LlmKeyCheck.Rejected);
    }

    [Fact]
    public async Task Reports_the_provider_unavailable_when_it_fails()
    {
        AnswerModels(HttpStatusCode.InternalServerError, """{"type":"error","error":{"type":"api_error","message":"boom"}}""");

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
    public async Task Sends_the_conversation_with_the_key_the_model_the_output_limit_and_the_user_id()
    {
        var userId = Guid.CreateVersion7();
        AnswerMessages("""{"input_tokens":10,"output_tokens":2}""");

        var response = await SendAsync(userId);

        response.Text.Should().Be("Hello");
        response.Usage.Should().BeEquivalentTo(new { InputTokenCount = 10, OutputTokenCount = 2 });
        var request = _server.LogEntries.Should().ContainSingle().Subject.RequestMessage!;
        AuthorizationOf(request).Should().Equal($"Bearer {ApiKey}");
        var body = JsonNode.Parse(request.Body!)!;
        body["model"]!.GetValue<string>().Should().Be(ProviderModelId);
        body["metadata"]!["user_id"]!.GetValue<string>().Should().Be(userId.ToString());
        body["max_tokens"]!.GetValue<int>().Should().Be(100);
        body["messages"]!.ToJsonString().Should().Contain("Hi");
    }

    [Fact]
    public async Task Reports_the_tokens_read_from_and_written_to_the_prompt_cache()
    {
        AnswerMessages("""{"input_tokens":10,"output_tokens":2,"cache_creation_input_tokens":300,"cache_read_input_tokens":700}""");

        var response = await SendAsync(Guid.CreateVersion7());

        response.Usage.Should().BeEquivalentTo(new { InputTokenCount = 1010, OutputTokenCount = 2, CachedInputTokenCount = 700 });
        response.Usage?.AdditionalCounts.Should().Contain(LlmUsageCounts.CacheWriteInputTokens, 300);
    }

    private static IEnumerable<string> AuthorizationOf(IRequestMessage request) =>
        request.Headers!.Single(header => header.Key.Equals(AuthorizationHeader, StringComparison.OrdinalIgnoreCase)).Value;

    private void AnswerModels(HttpStatusCode status, string body) =>
        _server.Given(Request.Create().WithPath(ModelsPath).UsingGet())
            .RespondWith(Response.Create().WithStatusCode(status).WithHeader("Content-Type", "application/json").WithBody(body));

    private void AnswerMessages(string usage) =>
        _server.Given(Request.Create().WithPath(MessagesPath).UsingPost())
            .RespondWith(Response.Create().WithHeader("Content-Type", "application/json").WithBody($$"""
                {"id":"msg_1","type":"message","role":"assistant","model":"{{ProviderModelId}}",
                 "content":[{"type":"text","text":"Hello"}],"stop_reason":"end_turn","stop_sequence":null,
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

    private AnthropicLlmClient CreateClient(TimeSpan? timeout = null) =>
        new(
            _services.GetRequiredService<IHttpClientFactory>(),
            Options.Create(new AnthropicOptions { BaseUrl = _server.Url!, MaxRetries = 0, Timeout = timeout ?? Timeout }));
}
