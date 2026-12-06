using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;

namespace Backend.Agent.Evaluation;

/// <summary>The self-hosted embedding server, with the model and revision of the local stack, its download kept between runs.</summary>
internal sealed class EmbeddingServer : IAsyncDisposable
{
    private const string Image =
        "ghcr.io/huggingface/text-embeddings-inference:cpu-1.9.4@sha256:2538ea1c9640d3763b15af668039d24172d063b42337b0c27796fc2be180c78d";

    private const string Model = "BAAI/bge-m3";

    private const string Revision = "5617a9f61b028005a4858fdac845db406aefb181";

    private const ushort Port = 8080;

    private const string MaxBatchTokens = "2048";

    private const string ModelsVolume = "kb-agent-evaluation-models";

    private const string ModelsDirectory = "/data";

    private const string HealthPath = "/health";

    private static readonly TimeSpan StartupTimeout = TimeSpan.FromMinutes(30);

    private readonly IContainer _container = new ContainerBuilder(Image)
        .WithCommand(
            $"--model-id={Model}", $"--revision={Revision}", $"--port={Port}", "--json-output", $"--max-batch-tokens={MaxBatchTokens}")
        .WithPortBinding(Port, assignRandomHostPort: true)
        .WithVolumeMount(ModelsVolume, ModelsDirectory)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(
            request => request.ForPort(Port).ForPath(HealthPath), strategy => strategy.WithTimeout(StartupTimeout)))
        .Build();

    /// <summary>The URL of the server, once started.</summary>
    public string Endpoint => new UriBuilder(Uri.UriSchemeHttp, _container.Hostname, _container.GetMappedPublicPort(Port)).ToString();

    /// <summary>Starts the server, downloading the model at the first run.</summary>
    /// <param name="cancellationToken">Cancels the start.</param>
    /// <returns>A task completed once the server answers.</returns>
    public Task StartAsync(CancellationToken cancellationToken) => _container.StartAsync(cancellationToken);

    public ValueTask DisposeAsync() => _container.DisposeAsync();
}
