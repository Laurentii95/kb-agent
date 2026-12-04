using Backend.Domain.Common;

namespace Backend.Domain.Agent;

/// <summary>The errors of the requests to the agent.</summary>
public static class AgentErrors
{
    /// <summary>The tenant has no default model, or no key of the provider of its default model.</summary>
    public static readonly Error ModelUnavailable = Error.Failure("agent.model_unavailable");
}
