using Backend.Application.Common.Abstractions;
using Backend.Application.Common.Paging;
using Backend.Domain.Accounts;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using MediatR;

namespace Backend.Application.Audit.SearchAuditEvents;

/// <summary>
/// Returns one page of the audit trail of the active tenant, filtered by action, time and actor address and sorted;
/// only owners and administrators see it.
/// </summary>
public sealed class SearchAuditEventsHandler
    : IRequestHandler<SearchAuditEventsQuery, Result<PagedResult<AuditEventDto>>>
{
    private readonly ICurrentUser _currentUser;

    private readonly ITenantAuditTrail _auditTrail;

    public SearchAuditEventsHandler(ICurrentUser currentUser, ITenantAuditTrail auditTrail)
    {
        _currentUser = currentUser;
        _auditTrail = auditTrail;
    }

    public async Task<Result<PagedResult<AuditEventDto>>> Handle(
        SearchAuditEventsQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { UserId: not null, TenantId: not null, TenantRole: { } role })
        {
            return AccountErrors.SessionInvalid;
        }

        if (role is not (TenantRole.Owner or TenantRole.Admin))
        {
            return AuditErrors.ReadForbidden;
        }

        var query = FilterBySearch(
            FilterByTime(FilterByAction(_auditTrail.Events, request.Action), request.OccurredFrom, request.OccurredTo),
            request.Search);
        var page = await Sort(query, request.Sort).ToPagedResultAsync(request.Page, cancellationToken);
        return new PagedResult<AuditEventDto>(
            page.Items.Select(AuditEventDto.From).ToList(), page.TotalCount, page.Offset, page.Limit);
    }

    private static IQueryable<AuditTrailEntry> FilterByAction(
        IQueryable<AuditTrailEntry> query, IReadOnlyList<AuditAction>? actions) =>
        actions is { Count: > 0 } ? query.Where(entry => actions.Contains(entry.Action)) : query;

    private static IQueryable<AuditTrailEntry> FilterByTime(
        IQueryable<AuditTrailEntry> query, DateTimeOffset? from, DateTimeOffset? to)
    {
        var filtered = from is { } start ? query.Where(entry => entry.OccurredAt >= start) : query;
        return to is { } end ? filtered.Where(entry => entry.OccurredAt < end) : filtered;
    }

    private static IQueryable<AuditTrailEntry> FilterBySearch(IQueryable<AuditTrailEntry> query, string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return query;
        }

        var text = search.Trim().ToLowerInvariant();
        return query.Where(entry => entry.ActorEmail != null && entry.ActorEmail.ToLower().Contains(text));
    }

    private static IQueryable<AuditTrailEntry> Sort(IQueryable<AuditTrailEntry> query, AuditEventSort sort) =>
        sort == AuditEventSort.OccurredAtAsc
            ? query.OrderBy(entry => entry.OccurredAt).ThenBy(entry => entry.Id)
            : query.OrderByDescending(entry => entry.OccurredAt).ThenByDescending(entry => entry.Id);
}
