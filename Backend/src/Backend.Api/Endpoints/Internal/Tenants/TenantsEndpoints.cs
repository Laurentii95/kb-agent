namespace Backend.Api.Endpoints.Internal.Tenants;

/// <summary>Route table of the tenants the signed-in caller creates, whatever the active tenant, if any.</summary>
public static class TenantsEndpoints
{
    /// <summary>Maps the routes of the tenants group, open only to signed-in callers.</summary>
    /// <param name="api">The internal API route group.</param>
    public static void MapTenants(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/tenants").WithTags("Tenants").RequireAuthorization();

        group.MapPost("/", CreateTenant.HandleAsync).WithName(nameof(CreateTenant));
    }
}
