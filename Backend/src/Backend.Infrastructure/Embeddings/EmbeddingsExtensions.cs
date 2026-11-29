using Backend.Application.Common.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Backend.Infrastructure.Embeddings;

/// <summary>Registration of the embedding provider.</summary>
public static class EmbeddingsExtensions
{
    /// <summary>Registers the embedding provider of the self-hosted embedding server, with options validated at startup.</summary>
    /// <param name="services">The application services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddEmbeddings(this IServiceCollection services)
    {
        services.AddOptions<EmbeddingsOptions>()
            .BindConfiguration(EmbeddingsOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient<IEmbeddingProvider, TeiEmbeddingProvider>((provider, client) =>
        {
            var options = provider.GetRequiredService<IOptions<EmbeddingsOptions>>().Value;
            client.BaseAddress = new Uri(options.Endpoint);
            client.Timeout = options.Timeout;
        });
        return services;
    }
}
