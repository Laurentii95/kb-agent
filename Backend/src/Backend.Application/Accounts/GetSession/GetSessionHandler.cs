using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Accounts.GetSession;

/// <summary>
/// Returns the session of the signed-in caller, checking that the account and the membership in the active tenant
/// still exist.
/// </summary>
public sealed class GetSessionHandler : IRequestHandler<GetSessionQuery, Result<SessionDto?>>
{
    private readonly ICurrentUser _currentUser;

    private readonly IUserAccounts _accounts;

    private readonly IAppDbContext _dbContext;

    public GetSessionHandler(ICurrentUser currentUser, IUserAccounts accounts, IAppDbContext dbContext)
    {
        _currentUser = currentUser;
        _accounts = accounts;
        _dbContext = dbContext;
    }

    public async Task<Result<SessionDto?>> Handle(GetSessionQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not { } userId)
        {
            return Result<SessionDto?>.Success(null);
        }

        if (await _accounts.FindByIdAsync(userId) is not { } account)
        {
            return AccountErrors.SessionInvalid;
        }

        var session = await _dbContext.Memberships
            .Where(membership => membership.UserId == userId)
            .Join(_dbContext.Tenants, membership => membership.TenantId, tenant => tenant.Id,
                (membership, tenant) => new SessionDto(
                    account.Id, account.Email, account.Language, account.Theme, tenant.Id, tenant.Name, membership.Role))
            .SingleOrDefaultAsync(cancellationToken);
        return session is null ? AccountErrors.SessionInvalid : session;
    }
}
