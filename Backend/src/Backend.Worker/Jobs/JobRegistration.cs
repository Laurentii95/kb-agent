using System.Text.Json;
using MediatR;

namespace Backend.Worker.Jobs;

/// <summary>How the worker runs the queued jobs of one type.</summary>
/// <param name="JobType">The name of the job type, as stored in the queue.</param>
/// <param name="RunAsync">Reads the job from its payload and sends it through the application pipeline.</param>
/// <param name="RunFailureAsync">Reads the job from its payload and sends the job that records its failure, if it has one.</param>
public sealed record JobRegistration(
    string JobType,
    Func<JsonDocument, ISender, CancellationToken, Task> RunAsync,
    Func<JsonDocument, ISender, CancellationToken, Task> RunFailureAsync);
