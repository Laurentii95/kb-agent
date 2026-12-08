using Backend.Api.Endpoints.Common;
using Backend.Application.Invitations.InspectInvitation;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Invitations;

/// <summary>Reads the pending invitation of a link, before the invited user accepts it.</summary>
public static class InspectInvitation
{
    /// <summary>The other values of the invitation link.</summary>
    /// <param name="TenantId">The tenant of the invitation.</param>
    /// <param name="Token">The secret token of the invitation.</param>
    public sealed record Request(Guid TenantId, string Token)
    {
        public override string ToString() => nameof(Request);
    }

    /// <summary>The invitation, as the invited user sees it.</summary>
    /// <param name="TenantName">The name of the workspace the user is invited to.</param>
    /// <param name="Email">The invited address.</param>
    /// <param name="Role">The role the user receives.</param>
    /// <param name="ExpiresAt">When the invitation stops being valid.</param>
    /// <param name="AccountExists">Whether the address already has an account; without one, accepting needs a password and creates the account.</param>
    public sealed record Response(string TenantName, string Email, TenantRole Role, DateTimeOffset ExpiresAt, bool AccountExists);

    /// <summary>Reads the invitation.</summary>
    /// <param name="id">The invitation, from the link.</param>
    /// <param name="request">The other values of the link.</param>
    /// <param name="sender">Sends the query.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The invitation; a failure when the link is wrong, already used, revoked or expired.</returns>
    public static async Task<Results<Ok<Response>, ProblemHttpResult>> HandleAsync(
        Guid id, Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new InspectInvitationQuery(request.TenantId, id, request.Token), cancellationToken);
        if (!result.IsSuccess)
        {
            return ErrorResults.Problem(result.Error, httpContext);
        }

        var invitation = result.Value;
        return TypedResults.Ok(new Response(
            invitation.TenantName, invitation.Email, invitation.Role, invitation.ExpiresAt, invitation.AccountExists));
    }
}
