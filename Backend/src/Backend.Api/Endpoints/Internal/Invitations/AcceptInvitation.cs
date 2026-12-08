using Backend.Api.Endpoints.Common;
using Backend.Application.Invitations.AcceptInvitation;
using Backend.Domain.Accounts;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Invitations;

/// <summary>Accepts the invitation of a link: the invited address joins the workspace, with a new account when it has none.</summary>
public static class AcceptInvitation
{
    /// <summary>The other values of the invitation link and, for an address without an account, the new account.</summary>
    /// <param name="TenantId">The tenant of the invitation.</param>
    /// <param name="Token">The secret token of the invitation.</param>
    /// <param name="Password">The password of the new account; required only when the address has no account.</param>
    /// <param name="Language">The language of the new account.</param>
    public sealed record Request(Guid TenantId, string Token, string? Password, Language Language)
    {
        public override string ToString() => nameof(Request);
    }

    /// <summary>Accepts the invitation; the user signs in afterwards.</summary>
    /// <param name="id">The invitation, from the link.</param>
    /// <param name="request">The other values of the link and the new account.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>No content; the invalid fields; a failure when the link is not valid; a conflict when the user is already a member.</returns>
    public static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        Guid id, Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new AcceptInvitationCommand(request.TenantId, id, request.Token, request.Password, request.Language), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : ErrorResults.Problem(result.Error, httpContext);
    }
}
