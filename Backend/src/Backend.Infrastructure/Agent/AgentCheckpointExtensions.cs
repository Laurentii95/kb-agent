using Backend.Application.Common.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Infrastructure.Agent;

/// <summary>Registration of the checkpoints of the paused requests to the agent.</summary>
public static class AgentCheckpointExtensions
{
    /// <summary>Registers the checkpoint store; it needs the application database and Data Protection.</summary>
    /// <param name="services">The application services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddAgentCheckpoints(this IServiceCollection services) =>
        services.AddScoped<IAgentCheckpoints, AgentCheckpoints>();
}
