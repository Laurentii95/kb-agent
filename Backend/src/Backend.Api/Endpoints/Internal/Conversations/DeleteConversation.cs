using Backend.Api.Endpoints.Common;
using Backend.Application.Conversations.DeleteConversation;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Conversations;

/// <summary>Deletes a conversation of the signed-in caller.</summary>
public static class DeleteConversation
{
    /// <summary>Deletes the conversation and its messages.</summary>
    /// <param name="id">The identifier of the conversation.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>No content; not found when it does not exist or belongs to someone else.</returns>
    public static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        Guid id, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeleteConversationCommand(id), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : ErrorResults.Problem(result.Error, httpContext);
    }
}
