using System.Security.Claims;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Tenants;
using Microsoft.AspNetCore.Http;

namespace Backend.Infrastructure.Identity;

/// <summary>
/// The current user read from the claims of the authenticated principal of the HTTP request, of the authentication
/// cookie being validated or of the real-time connection, unless an account use case acts as a user before sign-in or a
/// background job acts in a tenant.
/// </summary>
public sealed class ClaimsCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    private ActingUser? _actingUser;

    private ClaimsPrincipal? _principal;

    public ClaimsCurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid? UserId => _actingUser is { } acting ? acting.UserId : ReadGuid(CurrentUserClaimTypes.UserId);

    public Guid? TenantId => _actingUser is { } acting ? acting.TenantId : ReadGuid(CurrentUserClaimTypes.TenantId);

    public TenantRole? TenantRole => _actingUser is { } acting ? acting.TenantRole : ReadRole();

    /// <summary>Acts as a user for the rest of the request, instead of the authenticated principal.</summary>
    /// <param name="userId">The user the request acts as.</param>
    /// <param name="tenantId">The tenant to act in, if any.</param>
    /// <param name="tenantRole">The role of the user in that tenant, if any.</param>
    internal void ActAs(Guid userId, Guid? tenantId, TenantRole? tenantRole) =>
        _actingUser = new ActingUser(userId, tenantId, tenantRole);

    /// <summary>Acts in a tenant without a user for the rest of the request, instead of the authenticated principal.</summary>
    /// <param name="tenantId">The tenant to act in.</param>
    internal void ActInTenant(Guid tenantId) => _actingUser = new ActingUser(UserId: null, tenantId, TenantRole: null);

    /// <summary>
    /// Reads the user from a principal that is not the one of the HTTP request: the principal of a real-time connection,
    /// or the principal of the authentication cookie while it is validated.
    /// </summary>
    /// <param name="principal">The authenticated principal; <see langword="null"/> to read the HTTP request again.</param>
    internal void UsePrincipal(ClaimsPrincipal? principal) => _principal = principal;

    private TenantRole? ReadRole() =>
        Enum.TryParse<TenantRole>(ReadClaim(CurrentUserClaimTypes.TenantRole), ignoreCase: false, out var role)
        && Enum.IsDefined(role)
            ? role
            : null;

    private Guid? ReadGuid(string claimType) => Guid.TryParse(ReadClaim(claimType), out var value) ? value : null;

    private string? ReadClaim(string claimType)
    {
        var principal = _principal ?? _httpContextAccessor.HttpContext?.User;
        return principal?.Identity?.IsAuthenticated == true ? principal.FindFirstValue(claimType) : null;
    }

    private sealed record ActingUser(Guid? UserId, Guid? TenantId, TenantRole? TenantRole);
}
