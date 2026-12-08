namespace Backend.Api.Endpoints.Internal.Invitations;

/// <summary>Route table of the invitation links: open to whoever holds a link, signed in or not.</summary>
public static class InvitationsEndpoints
{
    /// <summary>Maps the routes of the invitations group.</summary>
    /// <param name="api">The internal API route group.</param>
    public static void MapInvitations(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/invitations").WithTags("Invitations");

        group.MapPost("/{id:guid}/inspect", InspectInvitation.HandleAsync).WithName(nameof(InspectInvitation));
        group.MapPost("/{id:guid}/accept", AcceptInvitation.HandleAsync).WithName(nameof(AcceptInvitation));
    }
}
