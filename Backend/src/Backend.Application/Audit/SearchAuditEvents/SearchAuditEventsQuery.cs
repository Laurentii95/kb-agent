using Backend.Application.Common.Paging;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Audit.SearchAuditEvents;

/// <summary>Searches the audit trail of the active tenant.</summary>
/// <param name="Action">The actions of the events, any of them; every action when empty.</param>
/// <param name="OccurredFrom">The earliest time of the events, inclusive; no lower bound when empty.</param>
/// <param name="OccurredTo">The time the events precede, exclusive; no upper bound when empty.</param>
/// <param name="Search">A text the email address of the actor contains, ignoring case; every event when empty.</param>
/// <param name="Page">The page of results to return.</param>
/// <param name="Sort">The order of the results.</param>
public sealed record SearchAuditEventsQuery(
    IReadOnlyList<AuditAction>? Action,
    DateTimeOffset? OccurredFrom,
    DateTimeOffset? OccurredTo,
    string? Search,
    PageRequest Page,
    AuditEventSort Sort = SearchAuditEventsQuery.DefaultSort)
    : IRequest<Result<PagedResult<AuditEventDto>>>, IPagedQuery
{
    public const AuditEventSort DefaultSort = AuditEventSort.OccurredAtDesc;
}
