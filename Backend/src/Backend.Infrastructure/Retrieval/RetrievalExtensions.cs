using Backend.Application.Common.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Infrastructure.Retrieval;

/// <summary>Registration of the search of the content of the documents.</summary>
public static class RetrievalExtensions
{
    /// <summary>Registers the retrieval service, with options validated at startup.</summary>
    /// <param name="services">The application services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddRetrieval(this IServiceCollection services)
    {
        services.AddOptions<RetrievalOptions>()
            .BindConfiguration(RetrievalOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddScoped<IDocumentRetrieval, DocumentRetrieval>();
        return services;
    }
}
