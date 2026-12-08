using Backend.Api.Endpoints.Common;
using Backend.Application.Members.RemoveMember;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Members;

/// <summary>Removes a member from the active tenant, with their grants on its collections.</summary>
public static class RemoveMember
{
    /// <summary>Removes the member.</summary>
    /// <param name="id">The membership.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>No content; forbidden unless the caller is an owner or an administrator; not found; a conflict when the member is the owner or the caller.</returns>
    public static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        Guid id, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RemoveMemberCommand(id), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : ErrorResults.Problem(result.Error, httpContext);
    }
}
