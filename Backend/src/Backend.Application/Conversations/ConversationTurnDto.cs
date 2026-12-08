namespace Backend.Application.Conversations;

/// <summary>A question added to a conversation of the current user, with the answer of the agent.</summary>
/// <param name="ConversationId">The conversation, new when the question started it.</param>
/// <param name="Title">The title of the conversation.</param>
/// <param name="ModelId">The catalog id of the model that answered, which the conversation continues with.</param>
/// <param name="Question">The question.</param>
/// <param name="Answer">The answer of the agent.</param>
public sealed record ConversationTurnDto(
    Guid ConversationId, string Title, string ModelId, ConversationMessageDto Question, ConversationMessageDto Answer);
