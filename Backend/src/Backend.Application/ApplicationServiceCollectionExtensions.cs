using Backend.Application.Common;
using Backend.Application.Common.Behaviors;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Backend.Application;

/// <summary>Registration of the use cases and their pipeline.</summary>
public static class ApplicationServiceCollectionExtensions
{
    /// <summary>Registers the command and query handlers with their pipeline behaviors.</summary>
    /// <param name="services">The application services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddOptions<MediatROptions>()
            .BindConfiguration(MediatROptions.SectionName)
            .ValidateDataAnnotations()
            .Validate<IHostEnvironment>(
                (options, environment) => !environment.IsProduction() || !string.IsNullOrWhiteSpace(options.LicenseKey),
                $"{MediatROptions.SectionName}:{nameof(MediatROptions.LicenseKey)} is required in Production.")
            .ValidateOnStart();

        services.AddMediatR(configuration =>
        {
            configuration.LicenseKeyFactory = provider => provider.GetRequiredService<IOptions<MediatROptions>>().Value.LicenseKey;
            configuration.RegisterServicesFromAssembly(typeof(ApplicationServiceCollectionExtensions).Assembly);
            configuration.AddOpenBehavior(typeof(TracingBehavior<,>));
        });

        return services;
    }
}
