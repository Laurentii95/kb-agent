using Backend.Application.Agent;
using Backend.Domain.Common;

namespace Backend.Application.Common.Abstractions;

/// <summary>Answers questions of the current user from the documents they can read.</summary>
public interface IAgent
{
    /// <summary>
    /// Answers a question of the current user from the documents they can read, citing them, with the default model of
    /// the active tenant, continuing the conversation of the earlier turns; the tokens used and the documents accessed
    /// are recorded.
    /// </summary>
    /// <param name="history">The earlier turns of the conversation, oldest first; only the most recent ones are sent to the model.</param>
    /// <param name="question">The question of the user.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The answer, or why the agent cannot answer.</returns>
    public Task<Result<AgentAnswer>> AskAsync(
        IReadOnlyList<ConversationTurn> history, string question, CancellationToken cancellationToken);
}
