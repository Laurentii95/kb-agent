using Backend.Domain.Agent;
using Microsoft.Extensions.AI;

namespace Backend.Application.Common.Abstractions;

/// <summary>
/// Keeps the conversation of a request to the agent paused until its user confirms the cost, so it resumes where it
/// stopped; encrypted at rest, since it holds document content.
/// </summary>
public interface IAgentCheckpoints
{
    /// <summary>Adds the checkpoint of a paused request, stored with the next save of the data.</summary>
    /// <param name="request">The request, waiting for the confirmation of its user.</param>
    /// <param name="messages">The conversation sent to the model so far.</param>
    /// <param name="expiresAt">When the request can no longer be resumed.</param>
    public void Add(AgentRequest request, IReadOnlyList<ChatMessage> messages, DateTimeOffset expiresAt);

    /// <summary>Takes the checkpoint of a paused request of a user, removed with the next save of the data.</summary>
    /// <param name="user">The user who asked; the checkpoints of other users are never returned.</param>
    /// <param name="agentRequestId">The paused request.</param>
    /// <param name="now">The current time; an expired checkpoint is not returned.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The conversation sent to the model so far, or <see langword="null"/> when there is none to resume.</returns>
    public Task<IReadOnlyList<ChatMessage>?> TakeAsync(
        ICurrentUser user, Guid agentRequestId, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Deletes the expired checkpoints of the active tenant.</summary>
    /// <param name="now">The current time.</param>
    /// <param name="cancellationToken">Cancels the deletion.</param>
    /// <returns>A task completed once they are deleted.</returns>
    public Task DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken);
}
