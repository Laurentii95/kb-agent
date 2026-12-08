using Backend.Application.Common.Paging;
using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Accounts.SearchUserTenants;

/// <summary>Searches the tenants the signed-in user is a member of.</summary>
/// <param name="Search">A text the name of the tenant contains, ignoring case; every tenant when empty.</param>
/// <param name="Page">The page of results to return.</param>
/// <param name="Sort">The order of the results.</param>
public sealed record SearchUserTenantsQuery(
    string? Search,
    PageRequest Page,
    UserTenantSort Sort = SearchUserTenantsQuery.DefaultSort)
    : IRequest<Result<PagedResult<UserTenant>>>, IPagedQuery
{
    public const UserTenantSort DefaultSort = UserTenantSort.NameAsc;
}
