using Backend.Application.Common;
using Backend.Application.Common.Behaviors;
using Backend.Application.Common.Jobs;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Backend.Application;

/// <summary>Registration of the use cases and their pipeline.</summary>
public static class ApplicationServiceCollectionExtensions
{
    /// <summary>
    /// Registers the command and query handlers with their validators and pipeline behaviors; the handlers of
    /// background jobs only when requested, so a process that does not run jobs can never run one inline.
    /// </summary>
    /// <param name="services">The application services.</param>
    /// <param name="includeJobHandlers">Whether to register the handlers of background jobs, for the worker.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services, bool includeJobHandlers = false)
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
            configuration.TypeEvaluator = type => includeJobHandlers || !IsJobHandler(type);
            configuration.AddOpenBehavior(typeof(TracingBehavior<,>));
            configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
            configuration.AddOpenBehavior(typeof(TransactionBehavior<,>));
        });
        services.AddValidatorsFromAssembly(typeof(ApplicationServiceCollectionExtensions).Assembly);

        return services;
    }

    private static bool IsJobHandler(Type type) =>
        type.GetInterfaces().Any(contract => contract.IsGenericType
            && (contract.GetGenericTypeDefinition() == typeof(IRequestHandler<>)
                || contract.GetGenericTypeDefinition() == typeof(IRequestHandler<,>))
            && contract.GetGenericArguments()[0].IsAssignableTo(typeof(IJob)));
}
