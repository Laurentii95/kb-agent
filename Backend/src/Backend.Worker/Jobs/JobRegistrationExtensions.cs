using System.Text.Json;
using Backend.Application.Common.Jobs;

namespace Backend.Worker.Jobs;

/// <summary>Registration of the job types the worker runs.</summary>
public static class JobRegistrationExtensions
{
    /// <summary>Lets the worker run the queued jobs of a type, through the application pipeline.</summary>
    /// <param name="services">The application services.</param>
    /// <typeparam name="TJob">The type of the job.</typeparam>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddJob<TJob>(this IServiceCollection services)
        where TJob : IJob
    {
        services.AddSingleton(new JobRegistration(
            TJob.JobType,
            async (payload, sender, cancellationToken) => await sender.Send(
                payload.Deserialize<TJob>() ?? throw new JsonException($"The payload of a {TJob.JobType} job is empty."),
                cancellationToken)));
        return services;
    }
}
