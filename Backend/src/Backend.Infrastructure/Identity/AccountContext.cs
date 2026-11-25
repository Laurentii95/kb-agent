using System.Data;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Tenants;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Identity;

/// <summary>Makes the current user, the query filters and Row-Level Security act as a user before sign-in.</summary>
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
    {
        _currentUser.ActAs(userId, tenantId, tenantRole);
        var connection = _dbContext.Database.GetDbConnection();
        if (connection.State == ConnectionState.Open)
        {
            await TenantSessionInterceptor.ApplyAsync(connection, _currentUser, cancellationToken);
        }
    }
}
