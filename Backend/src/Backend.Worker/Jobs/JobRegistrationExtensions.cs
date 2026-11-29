using System.Text.Json;
using Backend.Application.Common.Jobs;
using MediatR;

namespace Backend.Worker.Jobs;

/// <summary>Registration of the job types the worker runs.</summary>
public static class JobRegistrationExtensions
{
    /// <summary>Lets the worker run the queued jobs of a type, through the application pipeline.</summary>
    /// <param name="services">The application services.</param>
    /// <typeparam name="TJob">The type of the job.</typeparam>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddJob<TJob>(this IServiceCollection services)
        where TJob : IJob =>
        Register<TJob>(services, (_, _, _) => Task.CompletedTask);

    /// <summary>Lets the worker run the queued jobs of a type, and the job that records the failure of their last attempt, through the application pipeline.</summary>
    /// <param name="services">The application services.</param>
    /// <typeparam name="TJob">The type of the job.</typeparam>
    /// <typeparam name="TFailure">The type of the job that records the failure.</typeparam>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddJob<TJob, TFailure>(this IServiceCollection services)
        where TJob : IJob
        where TFailure : IFailureJob<TJob> =>
        Register<TJob>(
            services,
            async (job, sender, cancellationToken) => await sender.Send((object)TFailure.From(job), cancellationToken));

    private static IServiceCollection Register<TJob>(
        IServiceCollection services, Func<TJob, ISender, CancellationToken, Task> runFailureAsync)
        where TJob : IJob
    {
        services.AddSingleton(new JobRegistration(
            TJob.JobType,
            async (payload, sender, cancellationToken) => await sender.Send(Read<TJob>(payload), cancellationToken),
            (payload, sender, cancellationToken) => runFailureAsync(Read<TJob>(payload), sender, cancellationToken)));
        return services;
    }

    private static TJob Read<TJob>(JsonDocument payload)
        where TJob : IJob =>
        payload.Deserialize<TJob>() ?? throw new JsonException($"The payload of a {TJob.JobType} job is empty.");
}
