using Backend.Domain.Tenants;

namespace Backend.Application.Common.Abstractions;

/// <summary>The authentication cookie of the web UI, which carries the user and the active tenant.</summary>
public interface ISessionCookie
{
    /// <summary>Signs the user in, in the given tenant, replacing any previous session of the caller.</summary>
    /// <param name="userId">The user, with a verified password and a confirmed email address.</param>
    /// <param name="tenantId">The active tenant of the session.</param>
    /// <param name="tenantRole">The role of the user in that tenant.</param>
    /// <returns>A task completed once the cookie is issued.</returns>
    public Task SignInAsync(Guid userId, Guid tenantId, TenantRole tenantRole);

    /// <summary>Ends the session of the caller, if any.</summary>
    /// <returns>A task completed once the cookie is removed.</returns>
    public Task SignOutAsync();
}
