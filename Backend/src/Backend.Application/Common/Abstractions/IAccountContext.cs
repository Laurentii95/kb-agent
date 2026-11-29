using Backend.Domain.Tenants;

namespace Backend.Application.Common.Abstractions;

/// <summary>Lets the account use cases that run before the caller is signed in act as a user, and the background jobs act in a tenant.</summary>
public interface IAccountContext
{
    /// <summary>
    /// Acts as a user for the rest of the request: the current user, the active tenant of data access and the actor of
    /// audit events.
    /// </summary>
    /// <param name="userId">The user the request acts as.</param>
    /// <param name="tenantId">The tenant to act in; without one, only the user's own memberships are visible.</param>
    /// <param name="tenantRole">The role of the user in that tenant; without a tenant, none.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>A task completed once the data access acts as the user.</returns>
    public Task ActAsAsync(Guid userId, Guid? tenantId, TenantRole? tenantRole, CancellationToken cancellationToken);

    /// <summary>Acts in a tenant without a user for the rest of the request: the active tenant of data access only.</summary>
    /// <param name="tenantId">The tenant to act in.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>A task completed once the data access acts in the tenant.</returns>
    public Task ActInTenantAsync(Guid tenantId, CancellationToken cancellationToken);

    /// <summary>Lists the memberships of a user in every tenant, acting as that user without an active tenant.</summary>
    /// <param name="userId">The user the request acts as from now on.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The memberships of the user, oldest first.</returns>
    public Task<IReadOnlyList<Membership>> ListMembershipsAsync(Guid userId, CancellationToken cancellationToken);
}
