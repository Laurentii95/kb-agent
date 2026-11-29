using System.Security.Cryptography;
using System.Text;
using Backend.Application.Common.Abstractions;
using Backend.Infrastructure.Ingestion;

namespace Backend.Testing;

/// <summary>Computes deterministic embeddings derived from a hash of each text, or fails as an unavailable embedding server.</summary>
public sealed class FakeEmbeddingProvider : IEmbeddingProvider
{
    /// <summary>The model the fake embeddings are stored with.</summary>
    public const string FakeModel = "fake-embedding-model";

    /// <summary>Whether every call fails, as when the embedding server is unavailable.</summary>
    public bool Unavailable { get; set; }

    public string Model => FakeModel;

    public Task<IReadOnlyList<float[]>> EmbedAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken)
    {
        if (Unavailable)
        {
            throw new HttpRequestException("The fake embedding server is unavailable.");
        }

        return Task.FromResult<IReadOnlyList<float[]>>(texts.Select(EmbeddingOf).ToList());
    }

    private static float[] EmbeddingOf(string text)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        return Enumerable.Range(0, DocumentChunkStore.EmbeddingDimensions)
            .Select(index => hash[index % hash.Length] / (float)byte.MaxValue)
            .ToArray();
    }
}
