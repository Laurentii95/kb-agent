using Backend.Api.Endpoints.Common;
using Backend.Application.Invitations;
using Backend.Application.Invitations.CreateInvitation;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.TenantInvitations;

/// <summary>
/// Invites an email address to join the active tenant and emails the invitation link, in the language of the account of
/// the address or, without one, in the language of the caller.
/// </summary>
public static class CreateInvitation
{
    /// <summary>The new invitation.</summary>
    /// <param name="Email">The address to invite.</param>
    /// <param name="Role">The role the invited user receives: Admin or Member.</param>
    public sealed record Request(string Email, TenantRole Role)
    {
        public override string ToString() => nameof(Request);
    }

    /// <summary>The created invitation.</summary>
    /// <param name="Id">The identifier of the invitation.</param>
    /// <param name="Email">The invited address.</param>
    /// <param name="Role">The role the invited user receives.</param>
    /// <param name="Status">The state of the invitation: Pending.</param>
    /// <param name="CreatedAt">When the invitation was sent.</param>
    /// <param name="ExpiresAt">When the invitation stops being valid.</param>
    public sealed record Response(
        Guid Id, string Email, TenantRole Role, InvitationStatus Status, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt);

    /// <summary>Creates the invitation.</summary>
    /// <param name="request">The new invitation.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The created invitation; the invalid fields; forbidden unless the caller is an owner or an administrator; a conflict when the address is a member or already invited.</returns>
    public static async Task<Results<Created<Response>, ProblemHttpResult>> HandleAsync(
        Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new CreateInvitationCommand(request.Email, request.Role), cancellationToken);
        return result.IsSuccess
            ? TypedResults.Created((string?)null, ToResponse(result.Value))
            : ErrorResults.Problem(result.Error, httpContext);
    }

    private static Response ToResponse(InvitationDto invitation) =>
        new(invitation.Id, invitation.Email, invitation.Role, invitation.Status, invitation.CreatedAt, invitation.ExpiresAt);
}
