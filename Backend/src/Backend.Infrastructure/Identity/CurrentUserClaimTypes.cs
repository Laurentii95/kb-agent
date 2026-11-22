using System.Security.Claims;

namespace Backend.Infrastructure.Identity;

/// <summary>The claims of the authentication cookie that identify the user and the active tenant.</summary>
public static class CurrentUserClaimTypes
{
    public const string UserId = ClaimTypes.NameIdentifier;

    public const string TenantId = "tenant_id";

    public const string TenantRole = "tenant_role";
}
