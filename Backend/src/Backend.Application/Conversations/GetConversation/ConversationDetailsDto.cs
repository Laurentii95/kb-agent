namespace Backend.Application.Conversations.GetConversation;

/// <summary>A conversation of the current user, with its messages.</summary>
/// <param name="Conversation">The conversation.</param>
/// <param name="ModelId">
/// The catalog id of the model the conversation continues with: its own while usable, or else the default model;
/// <see langword="null"/> when no model is usable.
/// </param>
/// <param name="Messages">Its messages, in the order they were written; the answers the user may no longer see are hidden.</param>
public sealed record ConversationDetailsDto(ConversationDto Conversation, string? ModelId, IReadOnlyList<ConversationMessageDto> Messages);
