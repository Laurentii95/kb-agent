using System.Security.Claims;
using Backend.Domain.Tenants;
using Backend.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Backend.Infrastructure.Identity;

/// <summary>
/// Validates the authentication cookie on every request: the account must still be valid, and the user must still be a
/// member of the active tenant of the session, with the role the membership has now.
/// </summary>
internal static class SessionMembershipValidator
{
    /// <summary>
    /// Rejects the session and signs the caller out when the membership in its active tenant no longer exists, and
    /// applies the current role, renewing the cookie, when it changed.
    /// </summary>
    /// <param name="context">The cookie being validated.</param>
    /// <returns>A task completed once the principal of the request is decided.</returns>
    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        await SecurityStampValidator.ValidatePrincipalAsync(context);
        if (context.Principal is not { } principal)
        {
            return;
        }

        var services = context.HttpContext.RequestServices;
        var currentUser = services.GetRequiredService<ClaimsCurrentUser>();
        currentUser.UsePrincipal(principal);
        try
        {
            if (currentUser is not { UserId: { } userId, TenantId: { } tenantId })
            {
                return;
            }

            var role = await services.GetRequiredService<AppDbContext>().Memberships
                .Where(membership => membership.UserId == userId)
                .Select(membership => (TenantRole?)membership.Role)
                .SingleOrDefaultAsync(context.HttpContext.RequestAborted);
            if (role is not { } currentRole)
            {
                await RejectAsync(context, services, userId, tenantId);
            }
            else if (currentRole != currentUser.TenantRole)
            {
                context.ReplacePrincipal(WithRole(principal, currentRole));
                context.ShouldRenew = true;
            }
        }
        finally
        {
            currentUser.UsePrincipal(null);
        }
    }

    private static async Task RejectAsync(
        CookieValidatePrincipalContext context, IServiceProvider services, Guid userId, Guid tenantId)
    {
        services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(SessionMembershipValidator))
            .LogInformation("Session of user {UserId} ended: no longer a member of tenant {TenantId}", userId, tenantId);
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
    }

    private static ClaimsPrincipal WithRole(ClaimsPrincipal principal, TenantRole role)
    {
        var identity = new ClaimsIdentity(
            principal.Claims.Where(claim => claim.Type != CurrentUserClaimTypes.TenantRole),
            principal.Identity?.AuthenticationType);
        identity.AddClaim(new Claim(CurrentUserClaimTypes.TenantRole, role.ToString()));
        return new ClaimsPrincipal(identity);
    }
}
