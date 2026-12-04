using Backend.Application.Agent;
using Backend.Domain.Conversations;

namespace Backend.Application.Conversations;

/// <summary>A message of a conversation, as its owner sees it.</summary>
/// <param name="Id">The identifier of the message.</param>
/// <param name="Role">Who wrote the message.</param>
/// <param name="Content">The text of the message, in markdown for an answer; <see langword="null"/> when the answer is hidden.</param>
/// <param name="Hidden">Whether the answer used documents the owner can no longer read.</param>
/// <param name="Citations">The documents an answer cites, in the order they are first cited; none for a question or a hidden answer.</param>
/// <param name="CreatedAt">When the message was written.</param>
public sealed record ConversationMessageDto(
    Guid Id,
    ConversationMessageRole Role,
    string? Content,
    bool Hidden,
    IReadOnlyList<AgentCitation> Citations,
    DateTimeOffset CreatedAt)
{
    /// <summary>Describes a message the owner may see.</summary>
    /// <param name="message">The message.</param>
    /// <param name="citations">The documents the message cites.</param>
    /// <returns>The description of the message.</returns>
    public static ConversationMessageDto Visible(ConversationMessage message, IReadOnlyList<AgentCitation> citations) =>
        new(message.Id, message.Role, message.Content, Hidden: false, citations, message.CreatedAt);

    /// <summary>Describes an answer hidden from the owner, without its content.</summary>
    /// <param name="message">The answer.</param>
    /// <returns>The description of the answer.</returns>
    public static ConversationMessageDto HiddenAnswer(ConversationMessage message) =>
        new(message.Id, message.Role, Content: null, Hidden: true, [], message.CreatedAt);
}
