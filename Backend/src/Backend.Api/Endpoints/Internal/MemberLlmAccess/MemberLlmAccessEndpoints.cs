namespace Backend.Api.Endpoints.Internal.MemberLlmAccess;

/// <summary>Route table of the models each member of the active tenant can use and their usage limits.</summary>
public static class MemberLlmAccessEndpoints
{
    /// <summary>Maps the routes of the member model access group; the access is identified by the membership.</summary>
    /// <param name="admin">The administration route group of the internal API.</param>
    public static void MapMemberLlmAccess(this RouteGroupBuilder admin)
    {
        var group = admin.MapGroup("/member-llm-access").WithTags("MemberLlmAccess");

        group.MapGet("/{id:guid}", GetMemberLlmAccess.HandleAsync).WithName(nameof(GetMemberLlmAccess));
        group.MapPut("/{id:guid}", UpdateMemberLlmAccess.HandleAsync).WithName(nameof(UpdateMemberLlmAccess));
    }
}
