using System.Security.Claims;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Tenants;
using Microsoft.AspNetCore.Identity;

namespace Backend.Infrastructure.Identity;

/// <summary>The Identity authentication cookie, with the active tenant, the role and the language of the user as claims.</summary>
public sealed class SessionCookie : ISessionCookie
{
    private readonly SignInManager<User> _signInManager;

    public SessionCookie(SignInManager<User> signInManager)
    {
        _signInManager = signInManager;
    }

    public async Task SignInAsync(Guid userId, Guid tenantId, TenantRole tenantRole)
    {
        var user = await _signInManager.UserManager.FindByIdAsync(userId.ToString())
            ?? throw new InvalidOperationException($"The account {userId} does not exist.");
        await _signInManager.SignInWithClaimsAsync(user, isPersistent: false,
        [
            new Claim(CurrentUserClaimTypes.TenantId, tenantId.ToString()),
            new Claim(CurrentUserClaimTypes.TenantRole, tenantRole.ToString()),
            new Claim(CurrentUserClaimTypes.Language, user.Language.CultureName()),
        ]);
    }

    public Task SignOutAsync() => _signInManager.SignOutAsync();
}
