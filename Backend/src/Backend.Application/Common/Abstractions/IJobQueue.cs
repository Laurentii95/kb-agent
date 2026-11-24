using Backend.Application.Common.Jobs;

namespace Backend.Application.Common.Abstractions;

/// <summary>The queue of the jobs run in the background by the worker.</summary>
public interface IJobQueue
{
    /// <summary>Adds a job to the queue; it is saved with the next save of the changes, in the same transaction.</summary>
    /// <param name="job">The job to run.</param>
    /// <typeparam name="TJob">The type of the job.</typeparam>
    public void Enqueue<TJob>(TJob job)
        where TJob : IJob;
}
