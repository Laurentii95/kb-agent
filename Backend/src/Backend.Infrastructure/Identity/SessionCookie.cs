using System.Security.Claims;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Tenants;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;

namespace Backend.Infrastructure.Identity;

/// <summary>
/// The Identity authentication cookie, with the active tenant, the role and the language of the user as claims, and the
/// short-lived cookie of the two-factor step.
/// </summary>
public sealed class SessionCookie : ISessionCookie
{
    private readonly SignInManager<User> _signInManager;

    public SessionCookie(SignInManager<User> signInManager)
    {
        _signInManager = signInManager;
    }

    public async Task SignInAsync(Guid userId, Guid tenantId, TenantRole tenantRole)
    {
        await IssueAsync(await FindRequiredAsync(userId), tenantId.ToString(), tenantRole.ToString());
        await _signInManager.Context.SignOutAsync(IdentityConstants.TwoFactorUserIdScheme);
    }

    public Task BeginTwoFactorAsync(Guid userId)
    {
        var identity = new ClaimsIdentity(IdentityConstants.TwoFactorUserIdScheme);
        identity.AddClaim(new Claim(CurrentUserClaimTypes.UserId, userId.ToString()));
        return _signInManager.Context.SignInAsync(IdentityConstants.TwoFactorUserIdScheme, new ClaimsPrincipal(identity));
    }

    public async Task<Guid?> FindTwoFactorUserAsync()
    {
        var step = await _signInManager.Context.AuthenticateAsync(IdentityConstants.TwoFactorUserIdScheme);
        return Guid.TryParse(step.Principal?.FindFirstValue(CurrentUserClaimTypes.UserId), out var userId)
            ? userId
            : null;
    }

    public async Task RefreshAsync()
    {
        var principal = _signInManager.Context.User;
        var user = await _signInManager.UserManager.GetUserAsync(principal)
            ?? throw new InvalidOperationException("Only a signed-in user can refresh the session.");
        await IssueAsync(user, ReadRequiredClaim(principal, CurrentUserClaimTypes.TenantId),
            ReadRequiredClaim(principal, CurrentUserClaimTypes.TenantRole));
    }

    public Task SignOutAsync() => _signInManager.SignOutAsync();

    private Task IssueAsync(User user, string tenantId, string tenantRole) =>
        _signInManager.SignInWithClaimsAsync(user, isPersistent: false,
        [
            new Claim(CurrentUserClaimTypes.TenantId, tenantId),
            new Claim(CurrentUserClaimTypes.TenantRole, tenantRole),
            new Claim(CurrentUserClaimTypes.Language, user.Language.CultureName()),
        ]);

    private async Task<User> FindRequiredAsync(Guid userId) =>
        await _signInManager.UserManager.FindByIdAsync(userId.ToString())
        ?? throw new InvalidOperationException($"The account {userId} does not exist.");

    private static string ReadRequiredClaim(ClaimsPrincipal principal, string claimType) =>
        principal.FindFirstValue(claimType)
        ?? throw new InvalidOperationException($"The session has no {claimType} claim.");
}
