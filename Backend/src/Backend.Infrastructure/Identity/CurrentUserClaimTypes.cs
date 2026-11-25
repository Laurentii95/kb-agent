using System.Security.Claims;

namespace Backend.Infrastructure.Identity;

/// <summary>The claims of the authentication cookie that identify the user, the active tenant and the user's language.</summary>
public static class CurrentUserClaimTypes
{
    public const string UserId = ClaimTypes.NameIdentifier;

    public const string TenantId = "tenant_id";

    public const string TenantRole = "tenant_role";

    public const string Language = "language";

    /// <summary>The claims added at sign-in, kept when Identity refreshes the cookie.</summary>
    public static readonly IReadOnlyList<string> Session = [TenantId, TenantRole, Language];
}
