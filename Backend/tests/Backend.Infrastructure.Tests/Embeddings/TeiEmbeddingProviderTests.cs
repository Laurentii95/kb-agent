using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using AwesomeAssertions;
using Backend.Infrastructure.Embeddings;
using Microsoft.Extensions.Options;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using Xunit;

namespace Backend.Infrastructure.Tests.Embeddings;

public sealed class TeiEmbeddingProviderTests : IDisposable
{
    private const string EmbedPath = "/embed";

    private const int MaxBatchSize = 2;

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    private static readonly TimeSpan ShortTimeout = TimeSpan.FromMilliseconds(500);

    private readonly WireMockServer _server = WireMockServer.Start();

    public void Dispose() => _server.Stop();

    [Fact]
    public async Task Returns_one_embedding_per_text_in_their_order()
    {
        AnswerWithTextLengths();

        var embeddings = await CreateProvider().EmbedAsync(["a", "bb", "ccc"], TestContext.Current.CancellationToken);

        embeddings.Should().BeEquivalentTo(new[] { new[] { 1f, 0f }, [2f, 0f], [3f, 0f] }, options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task Sends_the_texts_in_batches_of_the_configured_size_without_truncation()
    {
        AnswerWithTextLengths();

        await CreateProvider().EmbedAsync(["a", "bb", "ccc"], TestContext.Current.CancellationToken);

        var bodies = _server.LogEntries.Select(entry => JsonNode.Parse(entry.RequestMessage?.Body ?? "")?.ToJsonString());
        bodies.Should().Equal(
            """{"inputs":["a","bb"],"truncate":false}""",
            """{"inputs":["ccc"],"truncate":false}""");
    }

    [Fact]
    public async Task Sends_no_request_when_there_are_no_texts()
    {
        AnswerWithTextLengths();

        var embeddings = await CreateProvider().EmbedAsync([], TestContext.Current.CancellationToken);

        embeddings.Should().BeEmpty();
        _server.LogEntries.Should().BeEmpty();
    }

    [Fact]
    public async Task Fails_when_the_server_returns_an_error()
    {
        _server.Given(Request.Create().WithPath(EmbedPath).UsingPost())
            .RespondWith(Response.Create().WithStatusCode(HttpStatusCode.UnprocessableEntity)
                .WithBody("""{"error":"Input validation error","error_type":"Validation"}"""));

        var embed = () => CreateProvider().EmbedAsync(["a"], TestContext.Current.CancellationToken);

        (await embed.Should().ThrowAsync<HttpRequestException>()).Which.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Fails_when_the_server_returns_fewer_embeddings_than_texts()
    {
        _server.Given(Request.Create().WithPath(EmbedPath).UsingPost())
            .RespondWith(Response.Create().WithHeader("Content-Type", "application/json").WithBody("[[1.0,0.0]]"));

        var embed = () => CreateProvider().EmbedAsync(["a", "bb"], TestContext.Current.CancellationToken);

        await embed.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task Fails_when_the_server_does_not_answer_within_the_timeout()
    {
        _server.Given(Request.Create().WithPath(EmbedPath).UsingPost())
            .RespondWith(Response.Create().WithDelay(ShortTimeout * 4).WithBody("[[1.0,0.0]]"));

        var embed = () => CreateProvider(ShortTimeout).EmbedAsync(["a"], TestContext.Current.CancellationToken);

        await embed.Should().ThrowAsync<TaskCanceledException>();
    }

    private void AnswerWithTextLengths() =>
        _server.Given(Request.Create().WithPath(EmbedPath).UsingPost())
            .RespondWith(Response.Create().WithHeader("Content-Type", "application/json").WithBody(request =>
            {
                var inputs = JsonNode.Parse(request.Body ?? "")?["inputs"]?.AsArray() ?? [];
                return JsonSerializer.Serialize(inputs.Select(input => new[] { (float)(input?.GetValue<string>().Length ?? 0), 0f }));
            }));

    private TeiEmbeddingProvider CreateProvider() => CreateProvider(Timeout);

    private TeiEmbeddingProvider CreateProvider(TimeSpan timeout)
    {
        var options = new EmbeddingsOptions
        {
            Endpoint = _server.Url ?? "",
            Model = "BAAI/bge-m3",
            MaxBatchSize = MaxBatchSize,
            Timeout = timeout,
        };
        var httpClient = new HttpClient { BaseAddress = new Uri(options.Endpoint), Timeout = options.Timeout };
        return new TeiEmbeddingProvider(httpClient, Options.Create(options));
    }
}
