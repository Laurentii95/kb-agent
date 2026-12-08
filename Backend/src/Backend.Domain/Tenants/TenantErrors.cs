using Backend.Domain.Common;

namespace Backend.Domain.Tenants;

/// <summary>The errors of the use cases on the tenants of the user.</summary>
public static class TenantErrors
{
    public const string NameInvalidCode = "tenants.name_invalid";

    /// <summary>The tenant does not exist, or the user is not a member of it.</summary>
    public static readonly Error NotFound = Error.NotFound("tenants.not_found");

    /// <summary>The user already owns as many tenants as the installation allows, so they cannot create another one.</summary>
    public static readonly Error OwnedLimitReached = Error.Conflict("tenants.owned_limit_reached");
}
