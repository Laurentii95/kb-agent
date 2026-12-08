using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Backend.Application.Invitations.AcceptInvitation;

/// <summary>
/// Makes the invited address a member of the tenant of a pending invitation, creating its account with a confirmed email
/// when it has none; the new account gets no tenant of its own, and the user signs in afterwards.
/// </summary>
public sealed class AcceptInvitationHandler : IRequestHandler<AcceptInvitationCommand, Result>
{
    private readonly InvitationLinks _invitationLinks;

    private readonly IUserAccounts _accounts;

    private readonly IAccountContext _accountContext;

    private readonly IAppDbContext _dbContext;

    private readonly IAuditLog _auditLog;

    private readonly TimeProvider _timeProvider;

    private readonly ILogger<AcceptInvitationHandler> _logger;

    public AcceptInvitationHandler(
        InvitationLinks invitationLinks,
        IUserAccounts accounts,
        IAccountContext accountContext,
        IAppDbContext dbContext,
        IAuditLog auditLog,
        TimeProvider timeProvider,
        ILogger<AcceptInvitationHandler> logger)
    {
        _invitationLinks = invitationLinks;
        _accounts = accounts;
        _accountContext = accountContext;
        _dbContext = dbContext;
        _auditLog = auditLog;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<Result> Handle(AcceptInvitationCommand request, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow();
        var invitation = await _invitationLinks.FindPendingAsync(
            request.TenantId, request.InvitationId, request.Token, now, cancellationToken);
        if (invitation is null)
        {
            return InvitationErrors.LinkInvalid;
        }

        var account = await _accounts.FindByEmailAsync(invitation.Email);
        if (account is null)
        {
            if (request.Password is not { } password)
            {
                return Error.Validation([new FieldError(nameof(AcceptInvitationCommand.Password), AccountErrors.PasswordInvalidCode)]);
            }

            account = await _accounts.CreateConfirmedAsync(invitation.Email, password, request.Language);
        }

        var userId = account.Id;
        await _accountContext.ActAsAsync(userId, invitation.TenantId, invitation.Role, cancellationToken);
        if (await _dbContext.Memberships.AnyAsync(membership => membership.UserId == userId, cancellationToken))
        {
            return InvitationErrors.AlreadyMember;
        }

        Join(invitation, userId, now);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation(
            "User {UserId} joined tenant {TenantId} with invitation {InvitationId}", userId, invitation.TenantId, invitation.Id);
        return Result.Success();
    }

    private void Join(TenantInvitation invitation, Guid userId, DateTimeOffset now)
    {
        var membership = Membership.Create(invitation.TenantId, userId, invitation.Role, now);
        invitation.Accept(now);
        _dbContext.Memberships.Add(membership);
        _auditLog.Record(AuditAction.InvitationAccepted, invitation.Id, new InvitationAcceptedMetadata(userId, invitation.Role));
        _auditLog.Record(AuditAction.MembershipCreated, membership.Id, new MembershipCreatedMetadata(userId, membership.Role));
    }
}
