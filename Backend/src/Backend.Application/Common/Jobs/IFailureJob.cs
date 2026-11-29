namespace Backend.Application.Common.Jobs;

/// <summary>A job that records the failure of a job of another type; the worker runs it right after that job's last failed attempt.</summary>
/// <typeparam name="TJob">The type of the job whose failure it records.</typeparam>
public interface IFailureJob<in TJob> : IJob
    where TJob : IJob
{
    /// <summary>Creates the job that records the failure of a job.</summary>
    /// <param name="job">The job whose last attempt failed.</param>
    /// <returns>The job that records the failure.</returns>
    public static abstract IJob From(TJob job);
}
