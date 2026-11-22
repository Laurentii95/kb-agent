using Backend.Domain.Tenants;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Common.Abstractions;

/// <summary>The regular data of the application, filtered by the active tenant of the current user.</summary>
public interface IAppDbContext
{
    /// <summary>The active tenant; empty when no tenant is active.</summary>
    public DbSet<Tenant> Tenants { get; }

    /// <summary>The memberships of the active tenant.</summary>
    public DbSet<Membership> Memberships { get; }

    /// <summary>Saves the pending changes in a single transaction.</summary>
    /// <param name="cancellationToken">Cancels the save.</param>
    /// <returns>The number of rows written.</returns>
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
