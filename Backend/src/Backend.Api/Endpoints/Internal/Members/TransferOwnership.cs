using Backend.Api.Endpoints.Common;
using Backend.Application.Members.TransferOwnership;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Members;

/// <summary>Transfers the ownership of the active tenant to another member; the caller, its owner, becomes an administrator.</summary>
public static class TransferOwnership
{
    /// <summary>The confirmation of the transfer.</summary>
    /// <param name="Password">The current password of the caller.</param>
    public sealed record Request(string Password);

    /// <summary>Transfers the ownership to the member.</summary>
    /// <param name="id">The membership of the new owner.</param>
    /// <param name="request">The confirmation.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>No content; the invalid fields; forbidden unless the caller is the owner; not found; a conflict when the member is the caller; a failure when the password is wrong.</returns>
    public static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        Guid id, Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new TransferOwnershipCommand(id, request.Password), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : ErrorResults.Problem(result.Error, httpContext);
    }
}
