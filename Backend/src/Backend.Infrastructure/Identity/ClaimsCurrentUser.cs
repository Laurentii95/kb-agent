using System.Security.Claims;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Tenants;
using Microsoft.AspNetCore.Http;

namespace Backend.Infrastructure.Identity;

/// <summary>The current user read from the claims of the authenticated principal of the HTTP request.</summary>
public sealed class ClaimsCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ClaimsCurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid? UserId => ReadGuid(CurrentUserClaimTypes.UserId);

    public Guid? TenantId => ReadGuid(CurrentUserClaimTypes.TenantId);

    public TenantRole? TenantRole =>
        Enum.TryParse<TenantRole>(ReadClaim(CurrentUserClaimTypes.TenantRole), ignoreCase: false, out var role)
        && Enum.IsDefined(role)
            ? role
            : null;

    private Guid? ReadGuid(string claimType) => Guid.TryParse(ReadClaim(claimType), out var value) ? value : null;

    private string? ReadClaim(string claimType)
    {
        var principal = _httpContextAccessor.HttpContext?.User;
        return principal?.Identity?.IsAuthenticated == true ? principal.FindFirstValue(claimType) : null;
    }
}
