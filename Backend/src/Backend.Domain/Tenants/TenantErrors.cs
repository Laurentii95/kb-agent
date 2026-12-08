using Backend.Domain.Common;

namespace Backend.Domain.Tenants;

/// <summary>The errors of the use cases on the tenants of the user.</summary>
public static class TenantErrors
{
    /// <summary>The tenant does not exist, or the user is not a member of it.</summary>
    public static readonly Error NotFound = Error.NotFound("tenants.not_found");
}
