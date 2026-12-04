using Backend.Api.Endpoints.Common;
using Backend.Application.Agent;
using Backend.Application.Conversations;
using Backend.Application.Conversations.AskQuestion;
using Backend.Domain.Conversations;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Conversations;

/// <summary>Asks the agent a question in a conversation of the signed-in caller.</summary>
public static class AskQuestion
{
    /// <summary>The question.</summary>
    /// <param name="Question">The question to the agent.</param>
    public sealed record Request(string Question);

    /// <summary>The question added to the conversation, with the answer of the agent.</summary>
    /// <param name="ConversationId">The conversation.</param>
    /// <param name="Title">The title of the conversation.</param>
    /// <param name="Question">The question.</param>
    /// <param name="Answer">The answer of the agent.</param>
    public sealed record Response(Guid ConversationId, string Title, Message Question, Message Answer);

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

    /// <summary>A document an answer cites.</summary>
    /// <param name="DocumentId">The document.</param>
    /// <param name="DocumentName">The name of the document.</param>
    public sealed record Citation(Guid DocumentId, string DocumentName);

    /// <summary>Asks the question in the conversation.</summary>
    /// <param name="id">The identifier of the conversation.</param>
    /// <param name="request">The question.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The new turn; the invalid fields; not found; a failure when the tenant has no usable model.</returns>
    public static async Task<Results<Ok<Response>, ProblemHttpResult>> HandleAsync(
        Guid id, Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new AskQuestionCommand(id, request.Question), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(ToResponse(result.Value)) : ErrorResults.Problem(result.Error, httpContext);
    }

    private static Response ToResponse(ConversationTurnDto turn) =>
        new(turn.ConversationId, turn.Title, ToMessage(turn.Question), ToMessage(turn.Answer));

    private static Message ToMessage(ConversationMessageDto message) =>
        new(message.Id, message.Role, message.Content, message.Hidden, message.Citations.Select(ToCitation).ToList(), message.CreatedAt);

    private static Citation ToCitation(AgentCitation citation) => new(citation.DocumentId, citation.DocumentName);
}
