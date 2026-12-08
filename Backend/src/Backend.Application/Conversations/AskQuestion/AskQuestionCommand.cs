using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Conversations.AskQuestion;

/// <summary>Asks the agent a question, in a new conversation of the current user or continuing one of theirs.</summary>
/// <param name="ConversationId">The conversation to continue; a new one is started when <see langword="null"/>.</param>
/// <param name="Question">The question.</param>
/// <param name="ConfirmedAgentRequestId">The paused request of the same question whose cost the user confirmed; <see langword="null"/> for a new request.</param>
/// <param name="ModelId">
/// The catalog id of the model chosen by the user, refused when not usable; when <see langword="null"/>, the model of the
/// conversation while usable, or the default model.
/// </param>
public sealed record AskQuestionCommand(Guid? ConversationId, string Question, Guid? ConfirmedAgentRequestId = null, string? ModelId = null)
    : IRequest<Result<AskQuestionOutcome>>;
