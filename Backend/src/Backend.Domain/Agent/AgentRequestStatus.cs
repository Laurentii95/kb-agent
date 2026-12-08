namespace Backend.Domain.Agent;

/// <summary>Where a request to the agent is in its life.</summary>
public enum AgentRequestStatus : short
{
    /// <summary>The agent is still working on the answer.</summary>
    Running = 1,

    /// <summary>The agent produced its answer.</summary>
    Completed = 2,

    /// <summary>The agent stopped without an answer, after an unexpected failure.</summary>
    Failed = 3,

    /// <summary>The agent paused before an expensive step, until the user confirms the cost.</summary>
    AwaitingConfirmation = 4,

    /// <summary>The user confirmed the cost, but the paused request could no longer be resumed, so a new one answered.</summary>
    Abandoned = 5,
}
