namespace Backend.Api.Endpoints.Internal.UsageLimit;

/// <summary>Route table of the monthly usage limit of the active tenant.</summary>
public static class UsageLimitEndpoints
{
    /// <summary>Maps the routes of the usage limit group.</summary>
    /// <param name="admin">The administration route group of the internal API.</param>
    public static void MapUsageLimit(this RouteGroupBuilder admin)
    {
        var group = admin.MapGroup("/usage-limit").WithTags("UsageLimit");

        group.MapGet("/", GetUsageLimit.HandleAsync).WithName(nameof(GetUsageLimit));
        group.MapPut("/", UpdateUsageLimit.HandleAsync).WithName(nameof(UpdateUsageLimit));
    }
}
