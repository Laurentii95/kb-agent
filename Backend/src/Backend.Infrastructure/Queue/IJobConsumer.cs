namespace Backend.Infrastructure.Queue;

/// <summary>Takes jobs from the queue and reports their outcome; every job runs at least once.</summary>
public interface IJobConsumer
{
    /// <summary>Takes the next job that is due, so no other consumer runs it while it is leased.</summary>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The leased job, or <see langword="null"/> when no job is due.</returns>
    public Task<LeasedJob?> LeaseAsync(CancellationToken cancellationToken);

    /// <summary>Removes a job that ran successfully from the queue.</summary>
    /// <param name="job">The job that completed.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    public Task CompleteAsync(LeasedJob job, CancellationToken cancellationToken);

    /// <summary>Schedules another attempt of a job that failed, or marks it failed when it has no attempts left.</summary>
    /// <param name="job">The job that failed.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    public Task FailAsync(LeasedJob job, CancellationToken cancellationToken);

    /// <summary>Counts the jobs in the queue by status, every status included.</summary>
    /// <returns>The number of jobs in each status.</returns>
    public IReadOnlyDictionary<JobStatus, int> CountByStatus();
}
