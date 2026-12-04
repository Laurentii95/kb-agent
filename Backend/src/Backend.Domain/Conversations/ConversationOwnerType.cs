namespace Backend.Domain.Conversations;

/// <summary>The kind of principal a conversation belongs to.</summary>
public enum ConversationOwnerType : short
{
    /// <summary>A user of the web apps.</summary>
    User = 1,
}
