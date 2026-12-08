using Backend.Agent.Tools;
using Backend.Application.Common.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Agent;

/// <summary>Registration of the agent.</summary>
public static class AgentServiceCollectionExtensions
{
    /// <summary>Registers the agent and its tools, with options validated at startup.</summary>
    /// <param name="services">The application services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddAgent(this IServiceCollection services)
    {
        services.AddOptions<AgentOptions>()
            .BindConfiguration(AgentOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate(
                options => options.SoftTokenBudget <= options.MaxTokenBudget,
                $"{AgentOptions.SectionName}: {nameof(AgentOptions.SoftTokenBudget)} is at most {nameof(AgentOptions.MaxTokenBudget)}.")
            .ValidateOnStart();

        services.AddScoped<IAgentTool, SearchDocumentsTool>();
        services.AddScoped<IAgentTool, ReadDocumentTool>();
        services.AddScoped<IAgentTool, ListDocumentsTool>();
        services.AddScoped<AgentToolCaller>();
        services.AddScoped<AgentModelCaller>();
        services.AddScoped<AgentRuns>();
        services.AddScoped<IAgent, AgentLoop>();
        return services;
    }
}
