using Backend.Infrastructure.Identity;

namespace Backend.Api.Endpoints.Internal.Conversations;

/// <summary>Route table of the conversations of the signed-in caller with the agent.</summary>
public static class ConversationsEndpoints
{
    /// <summary>Maps the routes of the conversations group, open only to the members of the active tenant.</summary>
    /// <param name="api">The internal API route group.</param>
    public static void MapConversations(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/conversations").WithTags("Conversations").RequireAuthorization(Policies.TenantMember);

        group.MapPost("/search", SearchConversations.HandleAsync).WithName(nameof(SearchConversations));
        group.MapGet("/{id:guid}", GetConversation.HandleAsync).WithName(nameof(GetConversation));
        group.MapPost("/", StartConversation.HandleAsync).WithName(nameof(StartConversation));
        group.MapPost("/{id:guid}/ask", AskQuestion.HandleAsync).WithName(nameof(AskQuestion));
        group.MapDelete("/{id:guid}", DeleteConversation.HandleAsync).WithName(nameof(DeleteConversation));
    }
}
