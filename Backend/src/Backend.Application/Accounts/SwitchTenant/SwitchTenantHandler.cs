using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Backend.Application.Accounts.SwitchTenant;

/// <summary>
/// Issues the authentication cookie again in another tenant the signed-in user is a member of, with the user's role
/// there; a tenant the user is not a member of is reported as not existing.
/// </summary>
public sealed class SwitchTenantHandler : IRequestHandler<SwitchTenantCommand, Result>
{
    private readonly ICurrentUser _currentUser;

    private readonly IUserTenants _userTenants;

    private readonly ISessionCookie _sessionCookie;

    private readonly ILogger<SwitchTenantHandler> _logger;

    public SwitchTenantHandler(
        ICurrentUser currentUser, IUserTenants userTenants, ISessionCookie sessionCookie, ILogger<SwitchTenantHandler> logger)
    {
        _currentUser = currentUser;
        _userTenants = userTenants;
        _sessionCookie = sessionCookie;
        _logger = logger;
    }

    public async Task<Result> Handle(SwitchTenantCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not { } userId)
        {
            return AccountErrors.SessionInvalid;
        }

        var role = await _userTenants.OfUser(userId)
            .Where(tenant => tenant.TenantId == request.TenantId)
            .Select(tenant => (TenantRole?)tenant.Role)
            .SingleOrDefaultAsync(cancellationToken);
        if (role is not { } tenantRole)
        {
            return TenantErrors.NotFound;
        }

        await _sessionCookie.SignInAsync(userId, request.TenantId, tenantRole);
        _logger.LogInformation("User {UserId} switched to tenant {TenantId}", userId, request.TenantId);
        return Result.Success();
    }
}
