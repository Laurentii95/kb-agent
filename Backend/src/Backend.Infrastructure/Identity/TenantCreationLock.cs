using Backend.Application.Common.Abstractions;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Identity;

/// <summary>A Postgres advisory lock per user, held until the end of the current transaction.</summary>
public sealed class TenantCreationLock : ITenantCreationLock
{
    private const int LockSeed = 1;

    private readonly AppDbContext _dbContext;

    public TenantCreationLock(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AcquireAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (_dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("The tenant creation lock is held only inside a transaction.");
        }

        await _dbContext.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({userId.ToString()}, {LockSeed}))", cancellationToken);
    }
}
