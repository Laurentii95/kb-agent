using Backend.Domain.Common;

namespace Backend.Domain.Conversations;

/// <summary>The errors of the conversation use cases.</summary>
public static class ConversationErrors
{
    public const string QuestionInvalidCode = "conversations.question_invalid";

    /// <summary>The conversation does not exist, or it belongs to someone else: the caller is never told which.</summary>
    public static readonly Error NotFound = Error.NotFound("conversations.not_found");
}
