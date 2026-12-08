using Backend.Api.Endpoints.Common;
using Backend.Application.Agent;
using Backend.Application.Conversations;
using Backend.Application.Conversations.AskQuestion;
using Backend.Domain.Conversations;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Conversations;

/// <summary>Starts a conversation of the signed-in caller with a question to the agent.</summary>
public static class StartConversation
{
    /// <summary>The question.</summary>
    /// <param name="Question">The question to the agent.</param>
    /// <param name="ConfirmedAgentRequestId">The paused request of the same question whose cost the caller confirmed; null for a new question.</param>
    /// <param name="ModelId">
    /// The catalog id of the model chosen by the caller, refused when not usable; null for the model of the conversation
    /// while usable, or else the default model.
    /// </param>
    public sealed record Request(string Question, Guid? ConfirmedAgentRequestId, string? ModelId);

    /// <summary>The question added to the conversation, with the answer of the agent.</summary>
    /// <param name="ConversationId">The conversation.</param>
    /// <param name="Title">The title of the conversation.</param>
    /// <param name="ModelId">The catalog id of the model that answered, which the conversation continues with.</param>
    /// <param name="Question">The question.</param>
    /// <param name="Answer">The answer of the agent.</param>
    public sealed record Response(Guid ConversationId, string Title, string ModelId, Message Question, Message Answer);

    /// <summary>A message of the conversation.</summary>
    /// <param name="Id">The identifier of the message.</param>
    /// <param name="Role">Who wrote the message.</param>
    /// <param name="Content">The text of the message, in markdown for an answer, citing documents with [[document id]] markers.</param>
    /// <param name="Hidden">Always false: a new answer uses only documents the caller can read.</param>
    /// <param name="Citations">The documents the answer cites, in the order they are first cited.</param>
    /// <param name="CreatedAt">When the message was written.</param>
    public sealed record Message(
        Guid Id,
        ConversationMessageRole Role,
        string? Content,
        bool Hidden,
        IReadOnlyList<Citation> Citations,
        DateTimeOffset CreatedAt);

    /// <summary>A request to the agent paused until the caller confirms its cost; nothing was added to the conversation.</summary>
    /// <param name="AgentRequestId">The paused request, to send back with the same question to confirm the cost.</param>
    /// <param name="Reason">Why the agent paused.</param>
    /// <param name="SpentCostUsd">The cost of the tokens used so far, estimated in US dollars.</param>
    /// <param name="EstimatedCostUsd">The highest cost of the whole request once confirmed, estimated in US dollars.</param>
    public sealed record Confirmation(Guid AgentRequestId, AgentConfirmationReason Reason, decimal SpentCostUsd, decimal EstimatedCostUsd);

    /// <summary>A document an answer cites.</summary>
    /// <param name="DocumentId">The document.</param>
    /// <param name="DocumentName">The name of the document.</param>
    public sealed record Citation(Guid DocumentId, string DocumentName);

    /// <summary>Asks the question in a new conversation.</summary>
    /// <param name="request">The question.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The new conversation with its first turn; the cost to confirm before the agent goes on, with no conversation
    /// started; the invalid fields; not found for a confirmed request that is not paused; a failure when the tenant has
    /// no usable model or the chosen model is not usable.
    /// </returns>
    public static async Task<Results<CreatedAtRoute<Response>, Accepted<Confirmation>, ProblemHttpResult>> HandleAsync(
        Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new AskQuestionCommand(null, request.Question, request.ConfirmedAgentRequestId, request.ModelId), cancellationToken);
        if (!result.IsSuccess)
        {
            return ErrorResults.Problem(result.Error, httpContext);
        }

        return result.Value switch
        {
            AskQuestionOutcome.Answered answered => TypedResults.CreatedAtRoute(
                ToResponse(answered.Turn), nameof(GetConversation), new { id = answered.Turn.ConversationId }),
            AskQuestionOutcome.ConfirmationRequired paused => TypedResults.Accepted((string?)null, ToConfirmation(paused.Confirmation)),
            _ => throw new InvalidOperationException("The question produced an unknown outcome."),
        };
    }

    private static Confirmation ToConfirmation(AgentConfirmation confirmation) =>
        new(confirmation.AgentRequestId, confirmation.Reason, confirmation.SpentCostUsd, confirmation.EstimatedCostUsd);

    private static Response ToResponse(ConversationTurnDto turn) =>
        new(turn.ConversationId, turn.Title, turn.ModelId, ToMessage(turn.Question), ToMessage(turn.Answer));

    private static Message ToMessage(ConversationMessageDto message) =>
        new(message.Id, message.Role, message.Content, message.Hidden, message.Citations.Select(ToCitation).ToList(), message.CreatedAt);

    private static Citation ToCitation(AgentCitation citation) => new(citation.DocumentId, citation.DocumentName);
}
