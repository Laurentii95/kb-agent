using System.Text.Json;

namespace Backend.Infrastructure.Queue;

/// <summary>A job taken from the queue by one consumer, hidden from the others until its lease expires.</summary>
/// <param name="Id">The identifier of the queued job.</param>
/// <param name="Type">The name of the job type, which selects its handler.</param>
/// <param name="Payload">The serialized job.</param>
/// <param name="Attempts">The number of attempts, this one included.</param>
/// <param name="TraceParent">The trace context of the operation that enqueued the job, if any.</param>
public sealed record LeasedJob(Guid Id, string Type, JsonDocument Payload, int Attempts, string? TraceParent);
