using Backend.Application.Agent;
using Backend.Domain.Common;

namespace Backend.Application.Common.Abstractions;

/// <summary>Answers questions of the current user from the documents they can read.</summary>
public interface IAgent
{
    /// <summary>
    /// Answers a question of the current user from the documents they can read, citing them, with the chosen model or
    /// the default model of the active tenant, continuing the conversation of the earlier turns; the tokens used and the documents accessed
    /// are recorded. A request that would exceed the token budget, or that is expensive from the start, pauses until the
    /// user confirms its cost, and then resumes where it stopped. A request is refused once the tenant reached its monthly
    /// usage limit, before it starts or before a step that would exceed it.
    /// </summary>
    /// <param name="history">The earlier turns of the conversation, oldest first; only the most recent ones are sent to the model.</param>
    /// <param name="question">The question of the user.</param>
    /// <param name="modelId">The catalog id of the model that answers, refused when not usable; the default model when <see langword="null"/>.</param>
    /// <param name="confirmedAgentRequestId">The paused request of the same question whose cost the user confirmed; <see langword="null"/> for a new request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The answer or the cost to confirm, or why the agent cannot answer.</returns>
    public Task<Result<AgentOutcome>> AskAsync(
        IReadOnlyList<ConversationTurn> history,
        string question,
        string? modelId,
        Guid? confirmedAgentRequestId,
        CancellationToken cancellationToken);
}
