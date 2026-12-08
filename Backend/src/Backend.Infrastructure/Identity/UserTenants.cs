using Backend.Application.Accounts;
using Backend.Application.Common.Abstractions;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Identity;

/// <summary>The tenants the current user is a member of, joined with their memberships.</summary>
public sealed class UserTenants : IUserTenants
{
    private readonly AppDbContext _dbContext;

    public UserTenants(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public IQueryable<UserTenant> OfUser(Guid userId) =>
        // The query filters show only the active tenant, and here every tenant of the user is read on purpose: Row-Level
        // Security still limits the rows to the memberships and the tenants of the current user.
        _dbContext.Memberships
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(membership => membership.UserId == userId)
            .Join(
                _dbContext.Tenants.IgnoreQueryFilters().AsNoTracking(),
                membership => membership.TenantId,
                tenant => tenant.Id,
                (membership, tenant) => new UserTenant { TenantId = tenant.Id, Name = tenant.Name, Role = membership.Role });
}
