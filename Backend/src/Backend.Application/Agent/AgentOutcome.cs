namespace Backend.Application.Agent;

/// <summary>What a request to the agent produced: an answer, or a pause until the user confirms the cost.</summary>
public abstract record AgentOutcome
{
    private AgentOutcome()
    {
    }

    /// <summary>The agent answered.</summary>
    /// <param name="Answer">The answer, with the documents it cites.</param>
    public sealed record Answered(AgentAnswer Answer) : AgentOutcome;

    /// <summary>The agent paused until the user confirms the cost of going on.</summary>
    /// <param name="Confirmation">The paused request, with the estimated cost.</param>
    public sealed record ConfirmationRequired(AgentConfirmation Confirmation) : AgentOutcome;
}
