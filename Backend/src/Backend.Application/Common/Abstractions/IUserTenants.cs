using Backend.Application.Accounts;

namespace Backend.Application.Common.Abstractions;

/// <summary>The tenants the current user is a member of, whatever the active tenant.</summary>
public interface IUserTenants
{
    /// <summary>Reads the tenants a user is a member of, with their role in each.</summary>
    /// <param name="userId">The user, who must be the current user.</param>
    /// <returns>The tenants of the user, read-only.</returns>
    public IQueryable<UserTenant> OfUser(Guid userId);
}
