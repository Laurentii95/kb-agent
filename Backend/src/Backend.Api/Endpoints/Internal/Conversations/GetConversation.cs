using Backend.Api.Endpoints.Common;
using Backend.Application.Agent;
using Backend.Application.Conversations;
using Backend.Application.Conversations.GetConversation;
using Backend.Domain.Conversations;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Conversations;

/// <summary>Returns a conversation of the signed-in caller with its messages.</summary>
public static class GetConversation
{
    /// <summary>The conversation.</summary>
    /// <param name="Id">The identifier of the conversation.</param>
    /// <param name="Title">The beginning of its first question.</param>
    /// <param name="CreatedAt">When the conversation started.</param>
    /// <param name="UpdatedAt">When its last turn was added.</param>
    /// <param name="ModelId">
    /// The catalog id of the model the conversation continues with: its own while usable, or else the default model;
    /// null when no model is usable.
    /// </param>
    /// <param name="Messages">Its messages, in the order they were written.</param>
    public sealed record Response(
        Guid Id, string Title, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, string? ModelId, IReadOnlyList<Message> Messages);

    /// <summary>A message of the conversation.</summary>
    /// <param name="Id">The identifier of the message.</param>
    /// <param name="Role">Who wrote the message.</param>
    /// <param name="Content">The text of the message, in markdown for an answer, citing documents with [[document id]] markers; null when the answer is hidden.</param>
    /// <param name="Hidden">Whether the answer used documents the caller can no longer read; its content is then not sent.</param>
    /// <param name="Citations">The documents an answer cites, in the order they are first cited; none for a question or a hidden answer.</param>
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

    /// <summary>Reads the conversation.</summary>
    /// <param name="id">The identifier of the conversation.</param>
    /// <param name="sender">Sends the query.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The conversation; not found when it does not exist or belongs to someone else.</returns>
    public static async Task<Results<Ok<Response>, ProblemHttpResult>> HandleAsync(
        Guid id, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetConversationQuery(id), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(ToResponse(result.Value)) : ErrorResults.Problem(result.Error, httpContext);
    }

    private static Response ToResponse(ConversationDetailsDto details) =>
        new(details.Conversation.Id, details.Conversation.Title, details.Conversation.CreatedAt, details.Conversation.UpdatedAt,
            details.ModelId, details.Messages.Select(ToMessage).ToList());

    private static Message ToMessage(ConversationMessageDto message) =>
        new(message.Id, message.Role, message.Content, message.Hidden, message.Citations.Select(ToCitation).ToList(), message.CreatedAt);

    private static Citation ToCitation(AgentCitation citation) => new(citation.DocumentId, citation.DocumentName);
}
