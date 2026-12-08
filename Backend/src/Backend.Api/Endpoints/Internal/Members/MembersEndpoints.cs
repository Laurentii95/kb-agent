using Backend.Infrastructure.Identity;

namespace Backend.Api.Endpoints.Internal.Members;

/// <summary>Route table of the members of the active tenant, managed by its owners and administrators.</summary>
public static class MembersEndpoints
{
    /// <summary>Maps the routes of the members group; the ownership is transferred by the owners only.</summary>
    /// <param name="admin">The administration route group of the internal API.</param>
    public static void MapMembers(this RouteGroupBuilder admin)
    {
        var group = admin.MapGroup("/members").WithTags("Members");

        group.MapPost("/search", SearchMembers.HandleAsync).WithName(nameof(SearchMembers));
        group.MapPut("/{id:guid}", ChangeMemberRole.HandleAsync).WithName(nameof(ChangeMemberRole));
        group.MapDelete("/{id:guid}", RemoveMember.HandleAsync).WithName(nameof(RemoveMember));
        group.MapPost("/{id:guid}/transfer-ownership", TransferOwnership.HandleAsync).WithName(nameof(TransferOwnership))
            .RequireAuthorization(Policies.TenantOwner);
    }
}
