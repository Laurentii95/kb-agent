using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Conversations.AskQuestion;

/// <summary>Asks the agent a question, in a new conversation of the current user or continuing one of theirs.</summary>
/// <param name="ConversationId">The conversation to continue; a new one is started when <see langword="null"/>.</param>
/// <param name="Question">The question.</param>
public sealed record AskQuestionCommand(Guid? ConversationId, string Question) : IRequest<Result<ConversationTurnDto>>;
