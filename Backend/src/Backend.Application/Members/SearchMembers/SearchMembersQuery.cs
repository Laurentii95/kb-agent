using Backend.Application.Common.Paging;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using MediatR;

namespace Backend.Application.Members.SearchMembers;

/// <summary>Searches the members of the active tenant.</summary>
/// <param name="Role">The roles the members have, any of them; every role when empty.</param>
/// <param name="Search">A text the email address contains, ignoring case; every member when empty.</param>
/// <param name="Page">The page of results to return.</param>
/// <param name="Sort">The order of the results.</param>
public sealed record SearchMembersQuery(
    IReadOnlyList<TenantRole>? Role,
    string? Search,
    PageRequest Page,
    MemberSort Sort = SearchMembersQuery.DefaultSort)
    : IRequest<Result<PagedResult<MemberDto>>>, IPagedQuery
{
    public const MemberSort DefaultSort = MemberSort.JoinedAtDesc;
}
