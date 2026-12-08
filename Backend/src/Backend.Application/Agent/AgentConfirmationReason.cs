namespace Backend.Application.Agent;

/// <summary>Why the agent asks the user to confirm the cost of a request before going on.</summary>
public enum AgentConfirmationReason
{
    /// <summary>The question requires going through many documents, so the request is expensive from the start.</summary>
    ExpensiveRequest = 1,

    /// <summary>The next step would exceed the token budget a request may use without confirmation.</summary>
    TokenBudgetReached = 2,
}
