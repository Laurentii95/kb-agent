namespace Backend.Infrastructure.Queue;

/// <summary>The state of a job in the queue; a completed job is deleted.</summary>
public enum JobStatus : short
{
    Pending = 1,
    Failed = 2,
}
