using Backend.Domain.Conversations;

namespace Backend.Application.Conversations;

/// <summary>A message of a conversation of the current user, with whether its owner may still see it.</summary>
public sealed class CheckedMessage
{
    public required ConversationMessage Message { get; init; }

    /// <summary>
    /// Whether the message is an answer that used a document its owner can no longer read, or whose request to the agent
    /// no longer exists: its content is never shown nor sent to the model.
    /// </summary>
    public required bool Hidden { get; init; }
}
