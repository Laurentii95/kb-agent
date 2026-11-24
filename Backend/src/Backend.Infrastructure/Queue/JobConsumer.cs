using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Backend.Infrastructure.Queue;

/// <summary>Takes jobs from the queue stored in the application database; consumers never take the same job at once.</summary>
public sealed class JobConsumer : IJobConsumer
{
    private const int RetryDelayGrowth = 2;

    private readonly AppDbContext _dbContext;

    private readonly TimeProvider _timeProvider;

    private readonly QueueOptions _options;

    public JobConsumer(AppDbContext dbContext, TimeProvider timeProvider, IOptions<QueueOptions> options)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
        _options = options.Value;
    }

    public async Task<LeasedJob?> LeaseAsync(CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow();
        await FailAbandonedJobsAsync(now, cancellationToken);
        return await LeaseNextAsync(now, cancellationToken);
    }

    public async Task CompleteAsync(LeasedJob job, CancellationToken cancellationToken)
    {
        await _dbContext.Jobs.Where(queued => queued.Id == job.Id).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task FailAsync(LeasedJob job, CancellationToken cancellationToken)
    {
        if (job.Attempts >= _options.MaxAttempts)
        {
            await MarkFailedAsync(job.Id, cancellationToken);
            return;
        }

        var runAfter = _timeProvider.GetUtcNow() + RetryDelay(job.Attempts);
        await _dbContext.Jobs.Where(queued => queued.Id == job.Id).ExecuteUpdateAsync(
            setters => setters
                .SetProperty(queued => queued.RunAfter, runAfter)
                .SetProperty(queued => queued.LockedUntil, (DateTimeOffset?)null),
            cancellationToken);
    }

    public IReadOnlyDictionary<JobStatus, int> CountByStatus()
    {
        var counts = _dbContext.Jobs.AsNoTracking()
            .GroupBy(queued => queued.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionary(count => count.Status, count => count.Count);
        return Enum.GetValues<JobStatus>().ToDictionary(status => status, status => counts.GetValueOrDefault(status));
    }

    private async Task FailAbandonedJobsAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        await _dbContext.Jobs
            .Where(queued => queued.Status == JobStatus.Pending
                && queued.Attempts >= _options.MaxAttempts
                && queued.LockedUntil <= now)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(queued => queued.Status, JobStatus.Failed)
                    .SetProperty(queued => queued.LockedUntil, (DateTimeOffset?)null),
                cancellationToken);
    }

    private async Task<LeasedJob?> LeaseNextAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var lockedUntil = now + _options.LeaseDuration;
        var leased = await _dbContext.Database.SqlQuery<LeasedJob>(
            $"""
            UPDATE jobs SET locked_until = {lockedUntil}, attempts = attempts + 1
            WHERE id = (
                SELECT id FROM jobs
                WHERE status = {(short)JobStatus.Pending}
                  AND run_after <= {now}
                  AND attempts < {_options.MaxAttempts}
                  AND (locked_until IS NULL OR locked_until <= {now})
                ORDER BY run_after, id
                LIMIT 1
                FOR UPDATE SKIP LOCKED)
            RETURNING id, type, payload, attempts, trace_parent
            """).ToListAsync(cancellationToken);
        return leased.SingleOrDefault();
    }

    private async Task MarkFailedAsync(Guid jobId, CancellationToken cancellationToken)
    {
        await _dbContext.Jobs.Where(queued => queued.Id == jobId).ExecuteUpdateAsync(
            setters => setters
                .SetProperty(queued => queued.Status, JobStatus.Failed)
                .SetProperty(queued => queued.LockedUntil, (DateTimeOffset?)null),
            cancellationToken);
    }

    private TimeSpan RetryDelay(int attempts) => _options.RetryDelay * Math.Pow(RetryDelayGrowth, attempts - 1);
}
