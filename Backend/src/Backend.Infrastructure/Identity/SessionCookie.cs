using System.Security.Claims;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Tenants;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;

namespace Backend.Infrastructure.Identity;

/// <summary>
/// The Identity authentication cookie, with the active tenant and the role, when the user has one, and the language of
/// the user as claims, and the short-lived cookie of the two-factor step.
/// </summary>
public sealed class SessionCookie : ISessionCookie
{
    private static readonly string[] TenantClaimTypes = [CurrentUserClaimTypes.TenantId, CurrentUserClaimTypes.TenantRole];

    private readonly SignInManager<User> _signInManager;

    public SessionCookie(SignInManager<User> signInManager)
    {
        _signInManager = signInManager;
    }

    public Task SignInAsync(Guid userId, Guid tenantId, TenantRole tenantRole) =>
        SignInWithClaimsAsync(userId,
        [
            new Claim(CurrentUserClaimTypes.TenantId, tenantId.ToString()),
            new Claim(CurrentUserClaimTypes.TenantRole, tenantRole.ToString()),
        ]);

    public Task SignInWithoutTenantAsync(Guid userId) => SignInWithClaimsAsync(userId, []);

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
        await IssueAsync(user, TenantClaimTypes
            .Select(principal.FindFirst)
            .OfType<Claim>()
            .Select(claim => new Claim(claim.Type, claim.Value)));
    }

    public Task SignOutAsync() => _signInManager.SignOutAsync();

    private async Task SignInWithClaimsAsync(Guid userId, IEnumerable<Claim> tenantClaims)
    {
        await IssueAsync(await FindRequiredAsync(userId), tenantClaims);
        await _signInManager.Context.SignOutAsync(IdentityConstants.TwoFactorUserIdScheme);
    }

    private Task IssueAsync(User user, IEnumerable<Claim> tenantClaims) =>
        _signInManager.SignInWithClaimsAsync(user, isPersistent: false,
            [.. tenantClaims, new Claim(CurrentUserClaimTypes.Language, user.Language.CultureName())]);

    private async Task<User> FindRequiredAsync(Guid userId) =>
        await _signInManager.UserManager.FindByIdAsync(userId.ToString())
        ?? throw new InvalidOperationException($"The account {userId} does not exist.");
}
