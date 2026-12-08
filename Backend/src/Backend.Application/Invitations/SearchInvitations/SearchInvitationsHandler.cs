using Backend.Application.Common.Abstractions;
using Backend.Application.Common.Paging;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Invitations.SearchInvitations;

/// <summary>
/// Returns one page of the invitations to join the active tenant, filtered by state and address and sorted; only owners
/// and administrators see them.
/// </summary>
public sealed class SearchInvitationsHandler : IRequestHandler<SearchInvitationsQuery, Result<PagedResult<InvitationDto>>>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    private readonly TimeProvider _timeProvider;

    public SearchInvitationsHandler(ICurrentUser currentUser, IAppDbContext dbContext, TimeProvider timeProvider)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task<Result<PagedResult<InvitationDto>>> Handle(
        SearchInvitationsQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { TenantId: not null, TenantRole: { } role })
        {
            return AccountErrors.SessionInvalid;
        }

        if (!InvitationRules.ManagesInvitations(role))
        {
            return InvitationErrors.ManageForbidden;
        }

        var now = _timeProvider.GetUtcNow();
        var query = FilterBySearch(FilterByStatus(_dbContext.TenantInvitations.AsNoTracking(), request.Status, now), request.Search);
        var page = await Sort(query, request.Sort).ToPagedResultAsync(request.Page, cancellationToken);
        return new PagedResult<InvitationDto>(
            page.Items.Select(invitation => InvitationDto.From(invitation, now)).ToList(),
            page.TotalCount,
            page.Offset,
            page.Limit);
    }

    private static IQueryable<TenantInvitation> FilterByStatus(
        IQueryable<TenantInvitation> query, IReadOnlyList<InvitationStatus>? statuses, DateTimeOffset now)
    {
        if (statuses is not { Count: > 0 })
        {
            return query;
        }

        var pending = statuses.Contains(InvitationStatus.Pending);
        var accepted = statuses.Contains(InvitationStatus.Accepted);
        var revoked = statuses.Contains(InvitationStatus.Revoked);
        var expired = statuses.Contains(InvitationStatus.Expired);
        return query.Where(invitation =>
            (accepted && invitation.AcceptedAt != null)
            || (revoked && invitation.AcceptedAt == null && invitation.RevokedAt != null)
            || (pending && invitation.AcceptedAt == null && invitation.RevokedAt == null && invitation.ExpiresAt > now)
            || (expired && invitation.AcceptedAt == null && invitation.RevokedAt == null && invitation.ExpiresAt <= now));
    }

    private static IQueryable<TenantInvitation> FilterBySearch(IQueryable<TenantInvitation> query, string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return query;
        }

        var text = InvitationRules.NormalizeEmail(search.Trim());
        return query.Where(invitation => invitation.Email.Contains(text));
    }

    private static IQueryable<TenantInvitation> Sort(IQueryable<TenantInvitation> query, InvitationSort sort)
    {
        var sorted = sort switch
        {
            InvitationSort.CreatedAtAsc => query.OrderBy(invitation => invitation.CreatedAt),
            InvitationSort.EmailAsc => query.OrderBy(invitation => invitation.Email),
            InvitationSort.EmailDesc => query.OrderByDescending(invitation => invitation.Email),
            _ => query.OrderByDescending(invitation => invitation.CreatedAt),
        };
        return sorted.ThenBy(invitation => invitation.Id);
    }
}
