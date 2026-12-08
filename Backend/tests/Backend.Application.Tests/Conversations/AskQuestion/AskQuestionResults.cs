using Backend.Application.Conversations;
using Backend.Application.Conversations.AskQuestion;
using Backend.Domain.Common;

namespace Backend.Application.Tests.Conversations.AskQuestion;

/// <summary>Reads the outcomes of the questions asked in the tests.</summary>
internal static class AskQuestionResults
{
    /// <summary>Reads the turn of a question the agent answered.</summary>
    /// <param name="result">The result of the question.</param>
    /// <returns>The new turn; throws when the agent did not answer.</returns>
    public static ConversationTurnDto Turn(this Result<AskQuestionOutcome> result) =>
        result.Value is AskQuestionOutcome.Answered answered
            ? answered.Turn
            : throw new InvalidOperationException("The agent did not answer.");
}
