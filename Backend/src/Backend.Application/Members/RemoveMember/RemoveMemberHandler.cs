using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Collections;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Members.RemoveMember;

/// <summary>
/// Removes a member from the active tenant together with their grants on its collections, so their access ends at once;
/// only owners and administrators remove members, never the owner or themselves.
/// </summary>
public sealed class RemoveMemberHandler : IRequestHandler<RemoveMemberCommand, Result>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    private readonly IAuditLog _auditLog;

    public RemoveMemberHandler(ICurrentUser currentUser, IAppDbContext dbContext, IAuditLog auditLog)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
        _auditLog = auditLog;
    }

    public async Task<Result> Handle(RemoveMemberCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { UserId: { } userId, TenantId: not null, TenantRole: { } role })
        {
            return AccountErrors.SessionInvalid;
        }

        if (!MemberRules.ManagesMembers(role))
        {
            return MembershipErrors.ManageForbidden;
        }

        var membership = await _dbContext.Memberships
            .SingleOrDefaultAsync(membership => membership.Id == request.MembershipId, cancellationToken);
        if (membership is null)
        {
            return MembershipErrors.NotFound;
        }

        if (MemberRules.FindManageError(userId, membership) is { } error)
        {
            return error;
        }

        var grants = await _dbContext.CollectionGrants
            .Where(grant => grant.PrincipalType == PrincipalType.User && grant.PrincipalId == membership.UserId)
            .ToListAsync(cancellationToken);
        _dbContext.CollectionGrants.RemoveRange(grants);
        _dbContext.Memberships.Remove(membership);
        _auditLog.Record(
            AuditAction.MembershipRemoved, membership.Id, new MembershipRemovedMetadata(membership.UserId, membership.Role));
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
