using Backend.Infrastructure.Identity;

namespace Backend.Api.Endpoints.Internal.Collections;

/// <summary>Route table of the collections the signed-in caller has a grant on.</summary>
public static class CollectionsEndpoints
{
    /// <summary>Maps the routes of the collections group, open only to the members of the active tenant.</summary>
    /// <param name="api">The internal API route group.</param>
    public static void MapCollections(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/collections").WithTags("Collections").RequireAuthorization(Policies.TenantMember);

        group.MapPost("/search", SearchCollections.HandleAsync).WithName(nameof(SearchCollections));
        group.MapGet("/{id:guid}", GetCollection.HandleAsync).WithName(nameof(GetCollection));
        group.MapPost("/", CreateCollection.HandleAsync).WithName(nameof(CreateCollection));
        group.MapPut("/{id:guid}", UpdateCollection.HandleAsync).WithName(nameof(UpdateCollection));
        group.MapDelete("/{id:guid}", DeleteCollection.HandleAsync).WithName(nameof(DeleteCollection));
    }
}
