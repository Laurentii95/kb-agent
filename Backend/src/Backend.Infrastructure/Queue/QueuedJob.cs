using System.Text.Json;

namespace Backend.Infrastructure.Queue;

/// <summary>A job waiting in the queue, or one that failed every attempt.</summary>
public sealed class QueuedJob
{
    private QueuedJob()
    {
    }

    public Guid Id { get; private set; }

    public string Type { get; private set; } = string.Empty;

    public JsonDocument Payload { get; private set; } = JsonDocument.Parse("{}");

    public JobStatus Status { get; private set; }

    public int Attempts { get; private set; }

    public DateTimeOffset RunAfter { get; private set; }

    public DateTimeOffset? LockedUntil { get; private set; }

    public string? TraceParent { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Creates a pending job that can run at once.</summary>
    /// <param name="type">The name of the job type, which selects its handler.</param>
    /// <param name="payload">The serialized job.</param>
    /// <param name="traceParent">The trace context of the operation that enqueued the job, if any.</param>
    /// <param name="createdAt">The current time.</param>
    /// <returns>The new job.</returns>
    public static QueuedJob Create(string type, JsonDocument payload, string? traceParent, DateTimeOffset createdAt) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            Type = type,
            Payload = payload,
            Status = JobStatus.Pending,
            Attempts = 0,
            RunAfter = createdAt,
            LockedUntil = null,
            TraceParent = traceParent,
            CreatedAt = createdAt,
        };
}
