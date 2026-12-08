namespace Backend.Application.Common.Abstractions;

/// <summary>Serializes the creations of tenants by the same user, so the limit on the tenants a user owns holds.</summary>
public interface ITenantCreationLock
{
    /// <summary>Waits until no other transaction is creating a tenant for the user, and holds the lock until this one ends.</summary>
    /// <param name="userId">The user creating a tenant.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task completed once the lock is held; it must run inside a transaction.</returns>
    public Task AcquireAsync(Guid userId, CancellationToken cancellationToken);
}
