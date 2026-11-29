using Backend.Application.Common.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Infrastructure.Ingestion;

/// <summary>Registration of the services that ingest documents.</summary>
public static class IngestionExtensions
{
    /// <summary>Registers the text extraction, the language detection and the store of the chunks of documents.</summary>
    /// <param name="services">The application services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddIngestion(this IServiceCollection services)
    {
        services.AddSingleton<ITextExtractor, TextExtractor>();
        services.AddSingleton<ILanguageDetector, WhatlangLanguageDetector>();
        services.AddScoped<IDocumentChunkStore, DocumentChunkStore>();
        return services;
    }
}
