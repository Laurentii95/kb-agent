namespace Backend.Application.Agent;

/// <summary>A request to the agent paused until the user confirms its cost, estimated with the prices of the catalog.</summary>
/// <param name="AgentRequestId">The paused request, to resume once confirmed.</param>
/// <param name="Reason">Why the agent paused.</param>
/// <param name="SpentCostUsd">The cost of the tokens used so far, in US dollars.</param>
/// <param name="EstimatedCostUsd">The highest cost of the whole request if the user confirms, in US dollars.</param>
public sealed record AgentConfirmation(
    Guid AgentRequestId, AgentConfirmationReason Reason, decimal SpentCostUsd, decimal EstimatedCostUsd);
