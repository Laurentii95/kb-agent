using Backend.Application.Common.Abstractions;
using Backend.Application.Profile;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Members.TransferOwnership;

/// <summary>
/// Makes another member the owner of the active tenant and the caller, its owner, an administrator, once the password
/// of the caller is confirmed; the tenant always has exactly one owner.
/// </summary>
public sealed class TransferOwnershipHandler : IRequestHandler<TransferOwnershipCommand, Result>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    private readonly ProfilePassword _profilePassword;

    private readonly IAuditLog _auditLog;

    public TransferOwnershipHandler(
        ICurrentUser currentUser, IAppDbContext dbContext, ProfilePassword profilePassword, IAuditLog auditLog)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
        _profilePassword = profilePassword;
        _auditLog = auditLog;
    }

    public async Task<Result> Handle(TransferOwnershipCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { UserId: { } userId, TenantId: not null, TenantRole: { } role })
        {
            return AccountErrors.SessionInvalid;
        }

        if (role != TenantRole.Owner)
        {
            return MembershipErrors.TransferForbidden;
        }

        var memberships = await _dbContext.Memberships
            .Where(membership => membership.Id == request.MembershipId || membership.UserId == userId)
            .ToListAsync(cancellationToken);
        var newOwner = memberships.SingleOrDefault(membership => membership.Id == request.MembershipId);
        if (newOwner is null)
        {
            return MembershipErrors.NotFound;
        }

        if (newOwner.UserId == userId)
        {
            return MembershipErrors.OwnMembership;
        }

        var confirmation = await _profilePassword.ConfirmAsync(userId, request.Password, cancellationToken);
        if (!confirmation.IsSuccess)
        {
            return confirmation;
        }

        memberships.Single(membership => membership.UserId == userId).TransferOwnershipTo(newOwner);
        _auditLog.Record(
            AuditAction.OwnershipTransferred, newOwner.Id, new OwnershipTransferredMetadata(userId, newOwner.UserId));
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
