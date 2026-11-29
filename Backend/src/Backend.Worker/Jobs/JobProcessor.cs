using System.Diagnostics;
using System.Diagnostics.Metrics;
using Backend.Infrastructure.Queue;
using MediatR;
using Microsoft.Extensions.Options;

namespace Backend.Worker.Jobs;

/// <summary>Runs the queued jobs one at a time, retrying the failed ones and recording the failure of their last attempt, until the process stops.</summary>
public sealed partial class JobProcessor : BackgroundService
{
    private const string InstrumentationName = "Backend.Worker";

    private const string QueueDepthInstrument = "queue.jobs";

    private const string StatusTag = "status";

    private const string JobIdTag = "job.id";

    private const string JobTypeTag = "job.type";

    private const string JobAttemptTag = "job.attempt";

    private static readonly ActivitySource ActivitySource = new(InstrumentationName);

    private readonly IServiceScopeFactory _scopeFactory;

    private readonly IReadOnlyDictionary<string, JobRegistration> _registrations;

    private readonly QueueOptions _options;

    private readonly TimeProvider _timeProvider;

    private readonly ILogger<JobProcessor> _logger;

    public JobProcessor(
        IServiceScopeFactory scopeFactory,
        IEnumerable<JobRegistration> registrations,
        IOptions<QueueOptions> options,
        TimeProvider timeProvider,
        IMeterFactory meterFactory,
        ILogger<JobProcessor> logger)
    {
        _scopeFactory = scopeFactory;
        _registrations = registrations.ToDictionary(registration => registration.JobType);
        _options = options.Value;
        _timeProvider = timeProvider;
        _logger = logger;
        meterFactory.Create(InstrumentationName)
            .CreateObservableGauge(QueueDepthInstrument, ReadQueueDepth, unit: "{job}", description: "Jobs in the queue, by status.");
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            if (!await ProcessNextAsync(stoppingToken))
            {
                await Task.Delay(_options.PollingInterval, _timeProvider, stoppingToken);
            }
        }
    }

    private async Task<bool> ProcessNextAsync(CancellationToken stoppingToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var consumer = scope.ServiceProvider.GetRequiredService<IJobConsumer>();
        if (await consumer.LeaseAsync(stoppingToken) is not { } job)
        {
            return false;
        }

        using var activity = StartActivity(job);
        try
        {
            await RunAsync(job, scope.ServiceProvider.GetRequiredService<ISender>(), stoppingToken);
            await consumer.CompleteAsync(job, stoppingToken);
        }
        catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
        {
            activity?.SetStatus(ActivityStatusCode.Error);
            LogFailure(job, exception);
            await consumer.FailAsync(job, stoppingToken);
            if (job.Attempts >= _options.MaxAttempts)
            {
                await RunFailureAsync(job, stoppingToken);
            }
        }

        return true;
    }

    private Task RunAsync(LeasedJob job, ISender sender, CancellationToken cancellationToken) =>
        _registrations.TryGetValue(job.Type, out var registration)
            ? registration.RunAsync(job.Payload, sender, cancellationToken)
            : throw new InvalidOperationException($"No handler is registered for jobs of type '{job.Type}'.");

    private async Task RunFailureAsync(LeasedJob job, CancellationToken stoppingToken)
    {
        if (!_registrations.TryGetValue(job.Type, out var registration))
        {
            return;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        try
        {
            await registration.RunFailureAsync(job.Payload, scope.ServiceProvider.GetRequiredService<ISender>(), stoppingToken);
        }
        catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
        {
            LogFailureNotRecorded(job.Id, job.Type, exception);
        }
    }

    private void LogFailure(LeasedJob job, Exception exception)
    {
        if (job.Attempts >= _options.MaxAttempts)
        {
            LogJobFailed(job.Id, job.Type, job.Attempts, exception);
            return;
        }

        LogJobRetried(job.Id, job.Type, job.Attempts, exception);
    }

    private List<Measurement<int>> ReadQueueDepth()
    {
        using var scope = _scopeFactory.CreateScope();
        return scope.ServiceProvider.GetRequiredService<IJobConsumer>().CountByStatus()
            .Select(count => new Measurement<int>(count.Value, new KeyValuePair<string, object?>(StatusTag, count.Key.ToString())))
            .ToList();
    }

    private static Activity? StartActivity(LeasedJob job)
    {
        ActivityContext.TryParse(job.TraceParent, null, out var parent);
        var activity = ActivitySource.StartActivity($"job {job.Type}", ActivityKind.Consumer, parent);
        activity?.SetTag(JobIdTag, job.Id);
        activity?.SetTag(JobTypeTag, job.Type);
        activity?.SetTag(JobAttemptTag, job.Attempts);
        return activity;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Job {JobId} of type {JobType} failed at attempt {Attempt} and will be retried")]
    private partial void LogJobRetried(Guid jobId, string jobType, int attempt, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "Job {JobId} of type {JobType} failed at attempt {Attempt}, the last one")]
    private partial void LogJobFailed(Guid jobId, string jobType, int attempt, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "The failure of job {JobId} of type {JobType} could not be recorded")]
    private partial void LogFailureNotRecorded(Guid jobId, string jobType, Exception exception);
}
