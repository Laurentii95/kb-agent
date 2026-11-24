using MediatR;

namespace Backend.Application.Common.Jobs;

/// <summary>A command run in the background by the worker, after the transaction that enqueued it is committed.</summary>
public interface IJob : IRequest
{
    /// <summary>The stable name of the job type, stored with every queued job; never changed once used.</summary>
    public static abstract string JobType { get; }
}
