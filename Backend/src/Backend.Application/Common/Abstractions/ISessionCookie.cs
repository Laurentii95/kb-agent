using Backend.Domain.Tenants;

namespace Backend.Application.Common.Abstractions;

/// <summary>The authentication cookie of the web UI, which carries the user and the active tenant.</summary>
public interface ISessionCookie
{
    /// <summary>
    /// Signs the user in, in the given tenant, replacing any previous session of the caller and ending any pending
    /// two-factor step.
    /// </summary>
    /// <param name="userId">The user, with a verified password and a confirmed email address.</param>
    /// <param name="tenantId">The active tenant of the session.</param>
    /// <param name="tenantRole">The role of the user in that tenant.</param>
    /// <returns>A task completed once the cookie is issued.</returns>
    public Task SignInAsync(Guid userId, Guid tenantId, TenantRole tenantRole);

    /// <summary>
    /// Signs in a user who belongs to no tenant, without an active tenant, replacing any previous session of the caller
    /// and ending any pending two-factor step.
    /// </summary>
    /// <param name="userId">The user, with a verified password and a confirmed email address.</param>
    /// <returns>A task completed once the cookie is issued.</returns>
    public Task SignInWithoutTenantAsync(Guid userId);

    /// <summary>
    /// Starts the two-factor step of a sign-in: remembers, for a few minutes, the user whose password was verified, until
    /// the second factor is verified too.
    /// </summary>
    /// <param name="userId">The user, with a verified password, a confirmed email address and two-factor enabled.</param>
    /// <returns>A task completed once the step is remembered.</returns>
    public Task BeginTwoFactorAsync(Guid userId);

    /// <summary>Finds the user of the pending two-factor step of the caller.</summary>
    /// <returns>The user, or <see langword="null"/> when no step is pending or it expired.</returns>
    public Task<Guid?> FindTwoFactorUserAsync();

    /// <summary>
    /// Issues the cookie of the signed-in caller again, with the current language of the user and the same tenant, or
    /// still without one, so the session survives a change of its security stamp.
    /// </summary>
    /// <returns>A task completed once the cookie is issued.</returns>
    public Task RefreshAsync();

    /// <summary>Ends the session of the caller, if any.</summary>
    /// <returns>A task completed once the cookie is removed.</returns>
    public Task SignOutAsync();
}
