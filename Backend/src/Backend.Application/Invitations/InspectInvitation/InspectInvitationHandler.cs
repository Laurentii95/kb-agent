using Backend.Application.Common.Abstractions;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Invitations.InspectInvitation;

/// <summary>Returns the pending invitation of a link, with its tenant, to whoever holds the link.</summary>
public sealed class InspectInvitationHandler : IRequestHandler<InspectInvitationQuery, Result<InvitationPreviewDto>>
{
    private readonly InvitationLinks _invitationLinks;

    private readonly IUserAccounts _accounts;

    private readonly IAppDbContext _dbContext;

    private readonly TimeProvider _timeProvider;

    public InspectInvitationHandler(
        InvitationLinks invitationLinks, IUserAccounts accounts, IAppDbContext dbContext, TimeProvider timeProvider)
    {
        _invitationLinks = invitationLinks;
        _accounts = accounts;
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task<Result<InvitationPreviewDto>> Handle(InspectInvitationQuery request, CancellationToken cancellationToken)
    {
        var invitation = await _invitationLinks.FindPendingAsync(
            request.TenantId, request.InvitationId, request.Token, _timeProvider.GetUtcNow(), cancellationToken);
        if (invitation is null)
        {
            return InvitationErrors.LinkInvalid;
        }

        var tenantName = await _dbContext.Tenants.Select(tenant => tenant.Name).SingleAsync(cancellationToken);
        var account = await _accounts.FindByEmailAsync(invitation.Email);
        return new InvitationPreviewDto(tenantName, invitation.Email, invitation.Role, invitation.ExpiresAt, account is not null);
    }
}
