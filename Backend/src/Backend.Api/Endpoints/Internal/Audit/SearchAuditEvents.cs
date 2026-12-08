using Backend.Api.Endpoints.Common;
using Backend.Application.Audit;
using Backend.Application.Audit.SearchAuditEvents;
using Backend.Application.Common.Paging;
using Backend.Domain.Audit;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Audit;

/// <summary>Searches the audit trail of the active tenant.</summary>
public static class SearchAuditEvents
{
    /// <summary>The filters of the search.</summary>
    /// <param name="Action">The actions of the events, any of them; every action when empty.</param>
    /// <param name="OccurredFrom">The earliest time of the events, inclusive; no lower bound when empty.</param>
    /// <param name="OccurredTo">The time the events precede, exclusive; no upper bound when empty.</param>
    /// <param name="Search">A text the email address of the actor contains, ignoring case; every event when empty.</param>
    public sealed record Request(
        IReadOnlyList<AuditAction>? Action, DateTimeOffset? OccurredFrom, DateTimeOffset? OccurredTo, string? Search);

    /// <summary>One page of the events found.</summary>
    /// <param name="Items">The events of the page.</param>
    /// <param name="TotalCount">The number of events found.</param>
    /// <param name="Offset">The number of events skipped before the page.</param>
    /// <param name="Limit">The maximum number of events of the page.</param>
    public sealed record Response(IReadOnlyList<Item> Items, int TotalCount, int Offset, int Limit);

    /// <summary>An event found.</summary>
    /// <param name="Id">The identifier of the event.</param>
    /// <param name="ActorType">Who performed the action.</param>
    /// <param name="ActorEmail">The email address of the user who performed the action; empty when the actor is not a user or their account no longer exists.</param>
    /// <param name="Action">What was done.</param>
    /// <param name="EntityType">The kind of entity the action applies to.</param>
    /// <param name="EntityId">The entity the action applies to.</param>
    /// <param name="OccurredAt">When the action was performed.</param>
    public sealed record Item(
        Guid Id,
        AuditActorType ActorType,
        string? ActorEmail,
        AuditAction Action,
        AuditEntityType EntityType,
        Guid EntityId,
        DateTimeOffset OccurredAt);

    /// <summary>Returns one page of the events that match the filters.</summary>
    /// <param name="request">The filters.</param>
    /// <param name="sender">Sends the query.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <param name="offset">The number of events to skip.</param>
    /// <param name="limit">The maximum number of events to return.</param>
    /// <param name="sort">The order of the events.</param>
    /// <returns>The page of events; the invalid fields; forbidden unless the caller is an owner or an administrator.</returns>
    public static async Task<Results<Ok<Response>, ProblemHttpResult>> HandleAsync(
        Request request,
        ISender sender,
        HttpContext httpContext,
        CancellationToken cancellationToken,
        int offset = PageRequest.DefaultOffset,
        int limit = PageRequest.DefaultLimit,
        AuditEventSort sort = SearchAuditEventsQuery.DefaultSort)
    {
        var result = await sender.Send(
            new SearchAuditEventsQuery(
                request.Action, request.OccurredFrom, request.OccurredTo, request.Search, new PageRequest(offset, limit), sort),
            cancellationToken);
        if (!result.IsSuccess)
        {
            return ErrorResults.Problem(result.Error, httpContext);
        }

        var page = result.Value;
        return TypedResults.Ok(new Response(page.Items.Select(ToItem).ToList(), page.TotalCount, page.Offset, page.Limit));
    }

    private static Item ToItem(AuditEventDto auditEvent) =>
        new(
            auditEvent.Id,
            auditEvent.ActorType,
            auditEvent.ActorEmail,
            auditEvent.Action,
            auditEvent.EntityType,
            auditEvent.EntityId,
            auditEvent.OccurredAt);
}
