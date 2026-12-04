namespace Backend.Domain.Conversations;

/// <summary>A question of the owner of a conversation, or an answer of the agent.</summary>
public sealed class ConversationMessage
{
    private ConversationMessage()
    {
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public Guid ConversationId { get; private set; }

    public ConversationMessageRole Role { get; private set; }

    /// <summary>The text of the message, in markdown for an answer.</summary>
    public string Content { get; private set; } = string.Empty;

    /// <summary>
    /// The request to the agent that produced an answer, which records the documents it used; <see langword="null"/>
    /// for a question, and for an answer whose request no longer exists.
    /// </summary>
    public Guid? AgentRequestId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    internal static ConversationMessage Create(
        Conversation conversation, ConversationMessageRole role, string content, Guid? agentRequestId, DateTimeOffset createdAt) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            TenantId = conversation.TenantId,
            ConversationId = conversation.Id,
            Role = role,
            Content = content,
            AgentRequestId = agentRequestId,
            CreatedAt = createdAt,
        };
}
