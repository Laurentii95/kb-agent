using Backend.Api.Endpoints.Common;
using Backend.Application.Accounts;
using Backend.Application.Accounts.SearchUserTenants;
using Backend.Application.Common.Paging;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Account;

/// <summary>Searches the tenants the signed-in user is a member of, the ones the session can switch to.</summary>
public static class SearchUserTenants
{
    /// <summary>The filters of the search.</summary>
    /// <param name="Search">A text the name of the tenant contains, ignoring case; every tenant when empty.</param>
    public sealed record Request(string? Search);

    /// <summary>One page of the tenants found.</summary>
    /// <param name="Items">The tenants of the page.</param>
    /// <param name="TotalCount">The number of tenants found.</param>
    /// <param name="Offset">The number of tenants skipped before the page.</param>
    /// <param name="Limit">The maximum number of tenants of the page.</param>
    public sealed record Response(IReadOnlyList<Item> Items, int TotalCount, int Offset, int Limit);

    /// <summary>A tenant of the user.</summary>
    /// <param name="TenantId">The identifier of the tenant.</param>
    /// <param name="Name">The name of the tenant.</param>
    /// <param name="Role">The role of the user in the tenant.</param>
    public sealed record Item(Guid TenantId, string Name, TenantRole Role);

    /// <summary>Returns one page of the tenants of the user that match the filters.</summary>
    /// <param name="request">The filters.</param>
    /// <param name="sender">Sends the query.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <param name="offset">The number of tenants to skip.</param>
    /// <param name="limit">The maximum number of tenants to return.</param>
    /// <param name="sort">The order of the tenants.</param>
    /// <returns>The page of tenants; the invalid fields.</returns>
    public static async Task<Results<Ok<Response>, ProblemHttpResult>> HandleAsync(
        Request request,
        ISender sender,
        HttpContext httpContext,
        CancellationToken cancellationToken,
        int offset = PageRequest.DefaultOffset,
        int limit = PageRequest.DefaultLimit,
        UserTenantSort sort = SearchUserTenantsQuery.DefaultSort)
    {
        var result = await sender.Send(
            new SearchUserTenantsQuery(request.Search, new PageRequest(offset, limit), sort), cancellationToken);
        if (!result.IsSuccess)
        {
            return ErrorResults.Problem(result.Error, httpContext);
        }

        var page = result.Value;
        return TypedResults.Ok(new Response(page.Items.Select(ToItem).ToList(), page.TotalCount, page.Offset, page.Limit));
    }

    private static Item ToItem(UserTenant tenant) => new(tenant.TenantId, tenant.Name, tenant.Role);
}
