using Backend.Application.Common.Abstractions;
using Backend.Domain.Tenants;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Invitations;

/// <summary>Finds the invitation of a link, for a caller who is not yet a member of its tenant.</summary>
public sealed class InvitationLinks
{
    private readonly IAccountContext _accountContext;

    private readonly IAppDbContext _dbContext;

    public InvitationLinks(IAccountContext accountContext, IAppDbContext dbContext)
    {
        _accountContext = accountContext;
        _dbContext = dbContext;
    }

    /// <summary>
    /// Finds the pending invitation of a link, acting in its tenant for the rest of the request; a wrong tenant,
    /// invitation or token, and an invitation no longer pending, all give nothing.
    /// </summary>
    /// <param name="tenantId">The tenant, from the link.</param>
    /// <param name="invitationId">The invitation, from the link.</param>
    /// <param name="token">The token, from the link.</param>
    /// <param name="now">The current time.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The pending invitation, or <see langword="null"/> when the link is not valid.</returns>
    public async Task<TenantInvitation?> FindPendingAsync(
        Guid tenantId, Guid invitationId, string token, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await _accountContext.ActInTenantAsync(tenantId, cancellationToken);
        var invitation = await _dbContext.TenantInvitations
            .SingleOrDefaultAsync(invitation => invitation.Id == invitationId, cancellationToken);
        return invitation is not null
               && InvitationTokens.Matches(token, invitation.TokenHash)
               && invitation.StatusAt(now) == InvitationStatus.Pending
            ? invitation
            : null;
    }
}
