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
}
