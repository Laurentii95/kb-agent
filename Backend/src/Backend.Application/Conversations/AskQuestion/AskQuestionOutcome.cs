using Backend.Application.Agent;

namespace Backend.Application.Conversations.AskQuestion;

/// <summary>What asking a question produced: the new turn of the conversation, or a cost the user must confirm first.</summary>
public abstract record AskQuestionOutcome
{
    private AskQuestionOutcome()
    {
    }

    /// <summary>The agent answered, and the question was added to the conversation with its answer.</summary>
    /// <param name="Turn">The new turn.</param>
    public sealed record Answered(ConversationTurnDto Turn) : AskQuestionOutcome;

    /// <summary>The agent paused until the user confirms the cost; nothing was added to the conversation.</summary>
    /// <param name="Confirmation">The paused request, with the estimated cost.</param>
    public sealed record ConfirmationRequired(AgentConfirmation Confirmation) : AskQuestionOutcome;
}
