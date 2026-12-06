using System.Net;
using System.Text.Json.Nodes;
using AwesomeAssertions;
using Backend.Application.Llm;
using Backend.Infrastructure.Llm;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WireMock;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using Xunit;

namespace Backend.Infrastructure.Tests.Llm;

public sealed class GeminiLlmClientTests : IDisposable
{
    private const string ApiKey = "AIza-tenant-key-1234";

    private const string ApiKeyHeader = "x-goog-api-key";

    private const string ApiVersion = "v1";

    private const string ModelsPath = "/v1/models";

    private const string ProviderModelId = "gemini-test-fast";

    private const string GenerateContentPath = $"/v1/models/{ProviderModelId}:generateContent";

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
        AnswerModels(HttpStatusCode.OK, """{"models":[]}""");

        var check = await CheckKeyAsync();

        check.Should().Be(LlmKeyCheck.Valid);
        ApiKeyOf(_server.LogEntries.Should().ContainSingle().Subject.RequestMessage!).Should().Equal(ApiKey);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, "INVALID_ARGUMENT")]
    [InlineData(HttpStatusCode.Unauthorized, "UNAUTHENTICATED")]
    [InlineData(HttpStatusCode.Forbidden, "PERMISSION_DENIED")]
    public async Task Rejects_a_key_the_provider_refuses(HttpStatusCode status, string errorStatus)
    {
        AnswerModels(status, $$$"""{"error":{"code":{{{(int)status}}},"message":"refused","status":"{{{errorStatus}}}"}}""");

        var check = await CheckKeyAsync();

        check.Should().Be(LlmKeyCheck.Rejected);
    }

    [Fact]
    public async Task Reports_the_provider_unavailable_when_it_fails()
    {
        AnswerModels(HttpStatusCode.InternalServerError, """{"error":{"code":500,"message":"boom","status":"INTERNAL"}}""");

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
    public async Task Sends_the_conversation_with_the_key_the_model_and_the_output_limit_in_a_single_request()
    {
        AnswerGenerateContent("""{"promptTokenCount":10,"candidatesTokenCount":2,"totalTokenCount":12}""");

        var response = await SendAsync();

        response.Text.Should().Be("Hello");
        response.Usage.Should().BeEquivalentTo(new { InputTokenCount = 10, OutputTokenCount = 2 });
        var request = _server.LogEntries.Should().ContainSingle().Subject.RequestMessage!;
        ApiKeyOf(request).Should().Equal(ApiKey);
        var body = JsonNode.Parse(request.Body!)!;
        body["generationConfig"]!["maxOutputTokens"]!.GetValue<int>().Should().Be(100);
        body["contents"]!.ToJsonString().Should().Contain("Hi");
    }

    [Fact]
    public async Task Reports_the_tokens_read_from_the_prompt_cache_and_none_written_to_it()
    {
        AnswerGenerateContent("""
            {"promptTokenCount":1010,"candidatesTokenCount":2,"totalTokenCount":1012,"cachedContentTokenCount":700}
            """);

        var response = await SendAsync();

        response.Usage.Should().BeEquivalentTo(new { InputTokenCount = 1010, OutputTokenCount = 2, CachedInputTokenCount = 700 });
        response.Usage?.AdditionalCounts.Should().Contain(LlmUsageCounts.CacheWriteInputTokens, 0);
    }

    private static IEnumerable<string> ApiKeyOf(IRequestMessage request) =>
        request.Headers!.Single(header => header.Key.Equals(ApiKeyHeader, StringComparison.OrdinalIgnoreCase)).Value;

    private void AnswerModels(HttpStatusCode status, string body) =>
        _server.Given(Request.Create().WithPath(ModelsPath).UsingGet())
            .RespondWith(Response.Create().WithStatusCode(status).WithHeader("Content-Type", "application/json").WithBody(body));

    private void AnswerGenerateContent(string usage) =>
        _server.Given(Request.Create().WithPath(GenerateContentPath).UsingPost())
            .RespondWith(Response.Create().WithHeader("Content-Type", "application/json").WithBody($$"""
                {"candidates":[{"content":{"role":"model","parts":[{"text":"Hello"}]},"finishReason":"STOP","index":0}],
                 "usageMetadata":{{usage}},"modelVersion":"{{ProviderModelId}}"}
                """));

    private Task<LlmKeyCheck> CheckKeyAsync(TimeSpan? timeout = null) =>
        CreateClient(timeout).CheckKeyAsync(ApiKey, TestContext.Current.CancellationToken);

    private Task<ChatResponse> SendAsync() =>
        CreateClient().GetResponseAsync(
            new LlmProviderRequest(ApiKey, ProviderModelId, MaxOutputTokens: 100, Guid.CreateVersion7()),
            [new ChatMessage(ChatRole.User, "Hi")],
            new ChatOptions { MaxOutputTokens = 100 },
            TestContext.Current.CancellationToken);

    private GeminiLlmClient CreateClient(TimeSpan? timeout = null) =>
        new(
            _services.GetRequiredService<IHttpClientFactory>(),
            Options.Create(new GeminiOptions
            {
                BaseUrl = _server.Url!,
                ApiVersion = ApiVersion,
                MaxRetries = 0,
                Timeout = timeout ?? Timeout,
            }));
}
