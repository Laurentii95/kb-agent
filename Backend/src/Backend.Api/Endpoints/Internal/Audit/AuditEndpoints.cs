namespace Backend.Api.Endpoints.Internal.Audit;

/// <summary>Route table of the audit trail of the active tenant, read by its owners and administrators.</summary>
public static class AuditEndpoints
{
    /// <summary>Maps the routes of the audit group.</summary>
    /// <param name="admin">The administration route group of the internal API.</param>
    public static void MapAudit(this RouteGroupBuilder admin)
    {
        var group = admin.MapGroup("/audit-events").WithTags("Audit");

        group.MapPost("/search", SearchAuditEvents.HandleAsync).WithName(nameof(SearchAuditEvents));
    }
}
