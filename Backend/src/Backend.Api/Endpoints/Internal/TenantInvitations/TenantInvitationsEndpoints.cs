namespace Backend.Api.Endpoints.Internal.TenantInvitations;

/// <summary>Route table of the invitations to join the active tenant, managed by its owners and administrators.</summary>
public static class TenantInvitationsEndpoints
{
    /// <summary>Maps the routes of the tenant invitations group.</summary>
    /// <param name="admin">The administration route group of the internal API.</param>
    public static void MapTenantInvitations(this RouteGroupBuilder admin)
    {
        var group = admin.MapGroup("/invitations").WithTags("TenantInvitations");

        group.MapPost("/search", SearchInvitations.HandleAsync).WithName(nameof(SearchInvitations));
        group.MapPost("/", CreateInvitation.HandleAsync).WithName(nameof(CreateInvitation));
        group.MapPost("/{id:guid}/revoke", RevokeInvitation.HandleAsync).WithName(nameof(RevokeInvitation));
    }
}
