using System.ComponentModel.DataAnnotations;

namespace Backend.Infrastructure.Embeddings;

/// <summary>The embedding server texts are embedded with, and the model it serves.</summary>
public sealed class EmbeddingsOptions
{
    public const string SectionName = "Embeddings";

    private const int MaxBatchSizeLimit = 512;

    private const string MinTimeout = "00:00:01";

    private const string MaxTimeout = "00:10:00";

    /// <summary>The URL of the embedding server.</summary>
    [Required, Url]
    public string Endpoint { get; init; } = default!;

    /// <summary>The model served by the embedding server.</summary>
    [Required]
    public string Model { get; init; } = default!;

    /// <summary>The largest number of texts sent to the server in one request.</summary>
    [Range(1, MaxBatchSizeLimit)]
    public int MaxBatchSize { get; init; }

    /// <summary>How long one request to the server may take.</summary>
    [Range(typeof(TimeSpan), MinTimeout, MaxTimeout)]
    public TimeSpan Timeout { get; init; }
}
