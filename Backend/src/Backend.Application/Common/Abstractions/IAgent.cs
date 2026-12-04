using Backend.Application.Agent;
using Backend.Domain.Common;

namespace Backend.Application.Common.Abstractions;

/// <summary>Answers questions of the current user from the documents they can read.</summary>
public interface IAgent
{
    /// <summary>
    /// Answers a question of the current user from the documents they can read, citing them, with the default model of
    /// the active tenant; the tokens used and the documents accessed are recorded.
    /// </summary>
    /// <param name="question">The question of the user.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The answer, or why the agent cannot answer.</returns>
    public Task<Result<AgentAnswer>> AskAsync(string question, CancellationToken cancellationToken);
}
