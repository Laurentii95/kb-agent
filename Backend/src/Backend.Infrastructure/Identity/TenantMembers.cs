using Backend.Application.Common.Abstractions;
using Backend.Application.Members;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Identity;

/// <summary>The members of the active tenant, joined with the accounts of their users.</summary>
public sealed class TenantMembers : ITenantMembers
{
    private readonly AppDbContext _dbContext;

    public TenantMembers(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public IQueryable<TenantMember> Members =>
        _dbContext.Memberships.AsNoTracking().Join(
            _dbContext.Users.AsNoTracking(),
            membership => membership.UserId,
            user => user.Id,
            (membership, user) => new TenantMember
            {
                Id = membership.Id,
                UserId = membership.UserId,
                Email = user.Email ?? string.Empty,
                Role = membership.Role,
                JoinedAt = membership.CreatedAt,
            });
}
