namespace Backend.Domain.Agent;

/// <summary>
/// The state of a request to the agent paused until its user confirms the cost, encrypted since it holds document
/// content; it is used once, and only until it expires.
/// </summary>
public sealed class AgentRequestCheckpoint
{
    private AgentRequestCheckpoint()
    {
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public Guid AgentRequestId { get; private set; }

    /// <summary>The conversation sent to the model so far, encrypted.</summary>
    public string ProtectedState { get; private set; } = string.Empty;

    /// <summary>When the request can no longer be resumed.</summary>
    public DateTimeOffset ExpiresAt { get; private set; }

    /// <summary>Creates the checkpoint of a paused request.</summary>
    /// <param name="request">The request, waiting for the confirmation of its user.</param>
    /// <param name="protectedState">The conversation sent to the model so far, encrypted.</param>
    /// <param name="expiresAt">When the request can no longer be resumed.</param>
    /// <returns>The new checkpoint.</returns>
    public static AgentRequestCheckpoint Create(AgentRequest request, string protectedState, DateTimeOffset expiresAt) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            TenantId = request.TenantId,
            AgentRequestId = request.Id,
            ProtectedState = protectedState,
            ExpiresAt = expiresAt,
        };
}
