using Backend.Application.Common.Abstractions;
using Backend.Application.Common.Paging;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Accounts.SearchUserTenants;

/// <summary>Returns one page of the tenants the signed-in user is a member of, filtered by name and sorted.</summary>
public sealed class SearchUserTenantsHandler : IRequestHandler<SearchUserTenantsQuery, Result<PagedResult<UserTenant>>>
{
    private readonly ICurrentUser _currentUser;

    private readonly IUserTenants _userTenants;

    public SearchUserTenantsHandler(ICurrentUser currentUser, IUserTenants userTenants)
    {
        _currentUser = currentUser;
        _userTenants = userTenants;
    }

    public async Task<Result<PagedResult<UserTenant>>> Handle(
        SearchUserTenantsQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not { } userId)
        {
            return AccountErrors.SessionInvalid;
        }

        var query = FilterBySearch(_userTenants.OfUser(userId), request.Search);
        return await Sort(query, request.Sort).ToPagedResultAsync(request.Page, cancellationToken);
    }

    private static IQueryable<UserTenant> FilterBySearch(IQueryable<UserTenant> query, string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return query;
        }

        var text = search.Trim().ToLowerInvariant();
        return query.Where(tenant => tenant.Name.ToLower().Contains(text));
    }

    private static IQueryable<UserTenant> Sort(IQueryable<UserTenant> query, UserTenantSort sort)
    {
        var sorted = sort switch
        {
            UserTenantSort.NameDesc => query.OrderByDescending(tenant => tenant.Name),
            _ => query.OrderBy(tenant => tenant.Name),
        };
        return sorted.ThenBy(tenant => tenant.TenantId);
    }
}
