using System.Net.Http.Json;
using Backend.Application.Common.Abstractions;
using Microsoft.Extensions.Options;

namespace Backend.Infrastructure.Embeddings;

/// <summary>Computes embeddings with a Text Embeddings Inference server.</summary>
public sealed class TeiEmbeddingProvider : IEmbeddingProvider
{
    private const string EmbedPath = "embed";

    private readonly HttpClient _httpClient;

    private readonly EmbeddingsOptions _options;

    public TeiEmbeddingProvider(HttpClient httpClient, IOptions<EmbeddingsOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public string Model => _options.Model;

    public async Task<IReadOnlyList<float[]>> EmbedAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken)
    {
        List<float[]> embeddings = new(texts.Count);
        foreach (var batch in texts.Chunk(_options.MaxBatchSize))
        {
            embeddings.AddRange(await EmbedBatchAsync(batch, cancellationToken));
        }
        return embeddings;
    }

    private async Task<float[][]> EmbedBatchAsync(string[] batch, CancellationToken cancellationToken)
    {
        using var response = await _httpClient.PostAsJsonAsync(EmbedPath, new EmbedRequest(batch, Truncate: false), cancellationToken);
        response.EnsureSuccessStatusCode();

        var embeddings = await response.Content.ReadFromJsonAsync<float[][]>(cancellationToken);
        if (embeddings is null || embeddings.Length != batch.Length)
        {
            throw new InvalidOperationException(
                $"The embedding server returned {embeddings?.Length ?? 0} embeddings for {batch.Length} texts.");
        }
        return embeddings;
    }

    private sealed record EmbedRequest(string[] Inputs, bool Truncate);
}
