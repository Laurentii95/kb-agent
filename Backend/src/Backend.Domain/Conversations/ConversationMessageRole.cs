namespace Backend.Domain.Conversations;

/// <summary>Who wrote a message of a conversation.</summary>
public enum ConversationMessageRole : short
{
    /// <summary>The owner of the conversation asked a question.</summary>
    User = 1,

    /// <summary>The agent answered.</summary>
    Assistant = 2,
}
