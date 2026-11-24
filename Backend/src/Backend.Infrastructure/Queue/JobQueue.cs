using System.Diagnostics;
using System.Text.Json;
using Backend.Application.Common.Abstractions;
using Backend.Application.Common.Jobs;
using Backend.Infrastructure.Persistence;

namespace Backend.Infrastructure.Queue;

/// <summary>The job queue stored in the application database, saved in the same transaction as the change that enqueues.</summary>
public sealed class JobQueue : IJobQueue
{
    private readonly AppDbContext _dbContext;

    private readonly TimeProvider _timeProvider;

    public JobQueue(AppDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public void Enqueue<TJob>(TJob job)
        where TJob : IJob
    {
        _dbContext.Jobs.Add(QueuedJob.Create(
            TJob.JobType, JsonSerializer.SerializeToDocument(job), Activity.Current?.Id, _timeProvider.GetUtcNow()));
    }
}
