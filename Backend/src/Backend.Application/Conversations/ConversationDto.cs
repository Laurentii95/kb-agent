using Backend.Domain.Conversations;

namespace Backend.Application.Conversations;

/// <summary>A conversation of the current user, without its messages.</summary>
/// <param name="Id">The identifier of the conversation.</param>
/// <param name="Title">The beginning of its first question.</param>
/// <param name="CreatedAt">When the conversation started.</param>
/// <param name="UpdatedAt">When its last turn was added.</param>
public sealed record ConversationDto(Guid Id, string Title, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    /// <summary>Describes a conversation.</summary>
    /// <param name="conversation">The conversation.</param>
    /// <returns>The description of the conversation.</returns>
    public static ConversationDto From(Conversation conversation) =>
        new(conversation.Id, conversation.Title, conversation.CreatedAt, conversation.UpdatedAt);
}
