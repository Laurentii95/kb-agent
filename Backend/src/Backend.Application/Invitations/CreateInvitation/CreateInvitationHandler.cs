using System.Globalization;
using Backend.Application.Accounts;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Backend.Application.Invitations.CreateInvitation;

/// <summary>
/// Creates a pending invitation to the active tenant and emails its link, in the language of the account of the address
/// or, without one, in the language of the request; only owners and administrators invite, and never a member of the
/// tenant or an address with a pending invitation.
/// </summary>
public sealed class CreateInvitationHandler : IRequestHandler<CreateInvitationCommand, Result<InvitationDto>>
{
    private readonly ICurrentUser _currentUser;

    private readonly IUserAccounts _accounts;

    private readonly IAppDbContext _dbContext;

    private readonly IAuditLog _auditLog;

    private readonly IJobQueue _jobQueue;

    private readonly AccountLinks _links;

    private readonly InvitationOptions _options;

    private readonly TimeProvider _timeProvider;

    public CreateInvitationHandler(
        ICurrentUser currentUser,
        IUserAccounts accounts,
        IAppDbContext dbContext,
        IAuditLog auditLog,
        IJobQueue jobQueue,
        AccountLinks links,
        IOptions<InvitationOptions> options,
        TimeProvider timeProvider)
    {
        _currentUser = currentUser;
        _accounts = accounts;
        _dbContext = dbContext;
        _auditLog = auditLog;
        _jobQueue = jobQueue;
        _links = links;
        _options = options.Value;
        _timeProvider = timeProvider;
    }

    public async Task<Result<InvitationDto>> Handle(CreateInvitationCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { UserId: { } userId, TenantId: { } tenantId, TenantRole: { } role })
        {
            return AccountErrors.SessionInvalid;
        }

        if (!InvitationRules.ManagesInvitations(role))
        {
            return InvitationErrors.ManageForbidden;
        }

        var email = InvitationRules.NormalizeEmail(request.Email);
        var now = _timeProvider.GetUtcNow();
        var account = await _accounts.FindByEmailAsync(email);
        if (await FindConflictAsync(email, account, now, cancellationToken) is { } conflict)
        {
            return conflict;
        }

        var tenantName = await _dbContext.Tenants.Select(tenant => tenant.Name).SingleAsync(cancellationToken);
        var (token, tokenHash) = InvitationTokens.Create();
        var invitation = TenantInvitation.Create(
            tenantId, email, request.Role, tokenHash, userId, now, now.AddDays(_options.ExpiryDays));

        _dbContext.TenantInvitations.Add(invitation);
        _auditLog.Record(AuditAction.InvitationCreated, invitation.Id, new InvitationCreatedMetadata(invitation.Role));
        _jobQueue.Enqueue(AccountEmails.Invitation(
            email,
            account?.Language ?? LanguageExtensions.FromCulture(CultureInfo.CurrentUICulture),
            tenantName,
            _options.ExpiryDays,
            _links.Invitation(tenantId, invitation.Id, token)));
        await _dbContext.SaveChangesAsync(cancellationToken);
        return InvitationDto.From(invitation, now);
    }

    private async Task<Error?> FindConflictAsync(
        string email, UserAccount? account, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (account is not null
            && await _dbContext.Memberships.AnyAsync(membership => membership.UserId == account.Id, cancellationToken))
        {
            return InvitationErrors.AlreadyMember;
        }

        var invited = await _dbContext.TenantInvitations
            .Where(invitation => invitation.Email == email)
            .AnyAsync(InvitationRules.PendingAt(now), cancellationToken);
        return invited ? InvitationErrors.AlreadyInvited : null;
    }
}
