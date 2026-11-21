namespace Backend.Api.Endpoints.Internal.Info;

/// <summary>Route table of the information about the running build.</summary>
public static class InfoEndpoints
{
    /// <summary>Maps the routes of the info group.</summary>
    /// <param name="api">The internal API route group.</param>
    public static void MapInfo(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/info").WithTags("Info");

        group.MapGet("/", GetInfo.HandleAsync).WithName(nameof(GetInfo));
    }
}
