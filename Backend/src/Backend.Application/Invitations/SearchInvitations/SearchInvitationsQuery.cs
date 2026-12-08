using Backend.Application.Common.Paging;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using MediatR;

namespace Backend.Application.Invitations.SearchInvitations;

/// <summary>Searches the invitations to join the active tenant.</summary>
/// <param name="Status">The states the invitations are in, any of them; every state when empty.</param>
/// <param name="Search">A text the address contains, ignoring case; every invitation when empty.</param>
/// <param name="Page">The page of results to return.</param>
/// <param name="Sort">The order of the results.</param>
public sealed record SearchInvitationsQuery(
    IReadOnlyList<InvitationStatus>? Status,
    string? Search,
    PageRequest Page,
    InvitationSort Sort = SearchInvitationsQuery.DefaultSort)
    : IRequest<Result<PagedResult<InvitationDto>>>, IPagedQuery
{
    public const InvitationSort DefaultSort = InvitationSort.CreatedAtDesc;
}
