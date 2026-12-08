using Backend.Api.Endpoints.Common;
using Backend.Application.Invitations.RevokeInvitation;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.TenantInvitations;

/// <summary>Revokes a pending invitation to join the active tenant, so its link stops working.</summary>
public static class RevokeInvitation
{
    /// <summary>Revokes the invitation.</summary>
    /// <param name="id">The invitation.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>No content; forbidden unless the caller is an owner or an administrator; not found; a conflict when the invitation is no longer pending.</returns>
    public static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        Guid id, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RevokeInvitationCommand(id), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : ErrorResults.Problem(result.Error, httpContext);
    }
}
