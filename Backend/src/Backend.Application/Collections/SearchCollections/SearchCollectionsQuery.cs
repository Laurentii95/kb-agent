using Backend.Application.Common.Paging;
using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Collections.SearchCollections;

/// <summary>Searches the collections the current user has a grant on.</summary>
/// <param name="Search">A text the name contains, ignoring case; every collection when empty.</param>
/// <param name="Page">The page of results to return.</param>
/// <param name="Sort">The order of the results.</param>
public sealed record SearchCollectionsQuery(string? Search, PageRequest Page, CollectionSort Sort = SearchCollectionsQuery.DefaultSort)
    : IRequest<Result<PagedResult<CollectionDto>>>, IPagedQuery
{
    public const CollectionSort DefaultSort = CollectionSort.NameAsc;
}
