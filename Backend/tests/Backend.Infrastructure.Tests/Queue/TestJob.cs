using Backend.Application.Common.Jobs;

namespace Backend.Infrastructure.Tests.Queue;

public sealed record TestJob(Guid Marker) : IJob
{
    public static string JobType => "Test";
}
