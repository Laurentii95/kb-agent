using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Invitations.RevokeInvitation;

/// <summary>Revokes a pending invitation of the active tenant; only owners and administrators revoke them.</summary>
public sealed class RevokeInvitationHandler : IRequestHandler<RevokeInvitationCommand, Result>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    private readonly IAuditLog _auditLog;

    private readonly TimeProvider _timeProvider;

    public RevokeInvitationHandler(
        ICurrentUser currentUser, IAppDbContext dbContext, IAuditLog auditLog, TimeProvider timeProvider)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
        _auditLog = auditLog;
        _timeProvider = timeProvider;
    }

    public async Task<Result> Handle(RevokeInvitationCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { TenantId: not null, TenantRole: { } role })
        {
            return AccountErrors.SessionInvalid;
        }

        if (!InvitationRules.ManagesInvitations(role))
        {
            return InvitationErrors.ManageForbidden;
        }

        var invitation = await _dbContext.TenantInvitations
            .SingleOrDefaultAsync(invitation => invitation.Id == request.InvitationId, cancellationToken);
        if (invitation is null)
        {
            return InvitationErrors.NotFound;
        }

        var now = _timeProvider.GetUtcNow();
        if (invitation.StatusAt(now) != InvitationStatus.Pending)
        {
            return InvitationErrors.NotPending;
        }

        invitation.Revoke(now);
        _auditLog.Record(AuditAction.InvitationRevoked, invitation.Id, new InvitationRevokedMetadata());
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
