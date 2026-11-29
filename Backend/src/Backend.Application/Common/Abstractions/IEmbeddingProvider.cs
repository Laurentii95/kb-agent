namespace Backend.Application.Common.Abstractions;

/// <summary>Computes the embeddings of texts, so they can be searched by meaning.</summary>
public interface IEmbeddingProvider
{
    /// <summary>The embedding model, stored with every embedding it computes.</summary>
    public string Model { get; }

    /// <summary>Computes one embedding for each text.</summary>
    /// <param name="texts">The texts to embed, each within the input limit of the model.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The embeddings, in the order of the texts.</returns>
    public Task<IReadOnlyList<float[]>> EmbedAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken);
}
