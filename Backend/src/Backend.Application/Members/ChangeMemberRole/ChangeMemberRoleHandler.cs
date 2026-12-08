using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Members.ChangeMemberRole;

/// <summary>
/// Changes the role of a member of the active tenant between administrator and member; only owners and administrators
/// change roles, never the role of the owner or their own.
/// </summary>
public sealed class ChangeMemberRoleHandler : IRequestHandler<ChangeMemberRoleCommand, Result>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    private readonly IAuditLog _auditLog;

    public ChangeMemberRoleHandler(ICurrentUser currentUser, IAppDbContext dbContext, IAuditLog auditLog)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
        _auditLog = auditLog;
    }

    public async Task<Result> Handle(ChangeMemberRoleCommand request, CancellationToken cancellationToken)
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

        var previousRole = membership.Role;
        if (previousRole == request.Role)
        {
            return Result.Success();
        }

        membership.ChangeRole(request.Role);
        _auditLog.Record(
            AuditAction.MembershipRoleChanged,
            membership.Id,
            new MembershipRoleChangedMetadata(membership.UserId, previousRole, membership.Role));
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
