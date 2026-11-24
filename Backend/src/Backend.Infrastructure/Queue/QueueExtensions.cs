using Microsoft.Extensions.DependencyInjection;

namespace Backend.Infrastructure.Queue;

/// <summary>Registration of the consumer side of the job queue, used by the worker.</summary>
public static class QueueExtensions
{
    /// <summary>Registers the job consumer with its options, validated at startup.</summary>
    /// <param name="services">The application services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddJobConsumer(this IServiceCollection services)
    {
        services.AddOptions<QueueOptions>()
            .BindConfiguration(QueueOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddScoped<IJobConsumer, JobConsumer>();
        return services;
    }
}
