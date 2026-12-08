using Backend.Infrastructure.Identity;

namespace Backend.Api.Endpoints.Internal.LlmModels;

/// <summary>Route table of the models the signed-in caller can use in the chat.</summary>
public static class LlmModelsEndpoints
{
    /// <summary>Maps the routes of the models group, open only to the members of the active tenant.</summary>
    /// <param name="api">The internal API route group.</param>
    public static void MapLlmModels(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/llm-models").WithTags("LlmModels").RequireAuthorization(Policies.TenantMember);

        group.MapPost("/search", SearchLlmModels.HandleAsync).WithName(nameof(SearchLlmModels));
    }
}
