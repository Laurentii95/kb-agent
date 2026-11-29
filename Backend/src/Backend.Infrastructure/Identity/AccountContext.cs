using System.Data;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Tenants;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Identity;

/// <summary>Makes the current user, the query filters and Row-Level Security act as a user before sign-in, or in a tenant without a user.</summary>
public sealed class AccountContext : IAccountContext
{
    private readonly ClaimsCurrentUser _currentUser;

    private readonly AppDbContext _dbContext;

    public AccountContext(ClaimsCurrentUser currentUser, AppDbContext dbContext)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
    }

    public async Task ActAsAsync(Guid userId, Guid? tenantId, TenantRole? tenantRole, CancellationToken cancellationToken)
        => await ActAsUserAsync(userId, tenantId, tenantRole, cancellationToken);

    public async Task ActInTenantAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        _currentUser.ActInTenant(tenantId);
        await ApplyToOpenConnectionAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Membership>> ListMembershipsAsync(Guid userId, CancellationToken cancellationToken)
    {
        await ActAsUserAsync(userId, tenantId: null, tenantRole: null, cancellationToken);

        // The query filter shows only the active tenant, and here there is none on purpose: Row-Level Security still
        // limits the rows to the memberships of this user.
        return await _dbContext.Memberships
            .IgnoreQueryFilters()
            .Where(membership => membership.UserId == userId)
            .OrderBy(membership => membership.CreatedAt)
            .ThenBy(membership => membership.Id)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    private async Task ActAsUserAsync(Guid userId, Guid? tenantId, TenantRole? tenantRole, CancellationToken cancellationToken)
    {
        _currentUser.ActAs(userId, tenantId, tenantRole);
        await ApplyToOpenConnectionAsync(cancellationToken);
    }

    private async Task ApplyToOpenConnectionAsync(CancellationToken cancellationToken)
    {
        var connection = _dbContext.Database.GetDbConnection();
        if (connection.State == ConnectionState.Open)
        {
            await TenantSessionInterceptor.ApplyAsync(connection, _currentUser, cancellationToken);
        }
    }
}
