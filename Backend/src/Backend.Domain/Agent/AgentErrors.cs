using Backend.Domain.Common;

namespace Backend.Domain.Agent;

/// <summary>The errors of the requests to the agent.</summary>
public static class AgentErrors
{
    /// <summary>The tenant has no default model, or no key of the provider of its default model.</summary>
    public static readonly Error ModelUnavailable = Error.Failure("agent.model_unavailable");

    /// <summary>The tenant has usable models, but the access of the user allows none of them.</summary>
    public static readonly Error NoModelAccess = Error.Failure("agent.no_model_access");

    /// <summary>The tenant reached its monthly usage limit, or the next step of the request would exceed it.</summary>
    public static readonly Error UsageLimitReached = Error.Failure("agent.usage_limit_reached");

    /// <summary>The user reached their own monthly usage limit in the tenant, or the next step of the request would exceed it.</summary>
    public static readonly Error MemberUsageLimitReached = Error.Failure("agent.member_usage_limit_reached");

    /// <summary>The request whose cost was confirmed is not a paused request of the caller.</summary>
    public static readonly Error ConfirmationNotFound = Error.NotFound("agent.confirmation_not_found");
}
