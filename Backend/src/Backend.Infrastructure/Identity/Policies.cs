using Backend.Domain.Tenants;
using Microsoft.AspNetCore.Authorization;

namespace Backend.Infrastructure.Identity;

/// <summary>The authorization policies that restrict endpoints by the role of the caller in the active tenant.</summary>
public static class Policies
{
    /// <summary>The members of the active tenant, whatever their role; a session without an active tenant is refused.</summary>
    public const string TenantMember = nameof(TenantMember);

    /// <summary>The owners and the administrators of the active tenant.</summary>
    public const string TenantAdmin = nameof(TenantAdmin);

    /// <summary>The owners of the active tenant.</summary>
    public const string TenantOwner = nameof(TenantOwner);

    /// <summary>Adds the policies of the tenant roles.</summary>
    /// <param name="builder">The authorization builder of the application.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static AuthorizationBuilder AddTenantPolicies(this AuthorizationBuilder builder) =>
        builder
            .AddPolicy(TenantMember, policy => policy.RequireClaim(
                CurrentUserClaimTypes.TenantRole, nameof(TenantRole.Owner), nameof(TenantRole.Admin), nameof(TenantRole.Member)))
            .AddPolicy(TenantAdmin, policy => policy.RequireClaim(
                CurrentUserClaimTypes.TenantRole, nameof(TenantRole.Owner), nameof(TenantRole.Admin)))
            .AddPolicy(TenantOwner, policy => policy.RequireClaim(CurrentUserClaimTypes.TenantRole, nameof(TenantRole.Owner)));
}
