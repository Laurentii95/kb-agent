using Backend.Application.Accounts;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Backend.Application.Tenants.CreateTenant;

/// <summary>
/// Creates a tenant with the signed-in user as its owner, while the tenants the user owns stay within the limit of the
/// installation, and issues the authentication cookie again in the new tenant.
/// </summary>
public sealed class CreateTenantHandler : IRequestHandler<CreateTenantCommand, Result<ActiveTenantDto>>
{
    private readonly ICurrentUser _currentUser;

    private readonly IUserTenants _userTenants;

    private readonly ITenantCreationLock _creationLock;

    private readonly IAccountContext _accountContext;

    private readonly IAppDbContext _dbContext;

    private readonly IAuditLog _auditLog;

    private readonly ISessionCookie _sessionCookie;

    private readonly TenantOptions _options;

    private readonly TimeProvider _timeProvider;

    private readonly ILogger<CreateTenantHandler> _logger;

    public CreateTenantHandler(
        ICurrentUser currentUser,
        IUserTenants userTenants,
        ITenantCreationLock creationLock,
        IAccountContext accountContext,
        IAppDbContext dbContext,
        IAuditLog auditLog,
        ISessionCookie sessionCookie,
        IOptions<TenantOptions> options,
        TimeProvider timeProvider,
        ILogger<CreateTenantHandler> logger)
    {
        _currentUser = currentUser;
        _userTenants = userTenants;
        _creationLock = creationLock;
        _accountContext = accountContext;
        _dbContext = dbContext;
        _auditLog = auditLog;
        _sessionCookie = sessionCookie;
        _options = options.Value;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<Result<ActiveTenantDto>> Handle(CreateTenantCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not { } userId)
        {
            return AccountErrors.SessionInvalid;
        }

        await _creationLock.AcquireAsync(userId, cancellationToken);
        var owned = await _userTenants.OfUser(userId).CountAsync(tenant => tenant.Role == TenantRole.Owner, cancellationToken);
        if (owned >= _options.MaxOwnedTenantsPerUser)
        {
            return TenantErrors.OwnedLimitReached;
        }

        var tenant = await CreateAsync(userId, request.Name.Trim(), cancellationToken);
        await _sessionCookie.SignInAsync(userId, tenant.Id, TenantRole.Owner);
        _logger.LogInformation("User {UserId} created tenant {TenantId}", userId, tenant.Id);
        return new ActiveTenantDto(tenant.Id, tenant.Name, TenantRole.Owner);
    }

    private async Task<Tenant> CreateAsync(Guid userId, string name, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow();
        var tenant = Tenant.Create(name, now);
        var membership = Membership.Create(tenant.Id, userId, TenantRole.Owner, now);

        await _accountContext.ActAsAsync(userId, tenant.Id, TenantRole.Owner, cancellationToken);
        _dbContext.Tenants.Add(tenant);
        _dbContext.Memberships.Add(membership);
        _auditLog.Record(AuditAction.TenantCreated, tenant.Id, new TenantCreatedMetadata(userId));
        _auditLog.Record(AuditAction.MembershipCreated, membership.Id, new MembershipCreatedMetadata(userId, membership.Role));
        await _dbContext.SaveChangesAsync(cancellationToken);
        return tenant;
    }
}
