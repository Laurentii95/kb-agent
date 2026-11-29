using Backend.Api.Endpoints.Common;
using Backend.Application.Collections;
using Backend.Application.Collections.SearchCollections;
using Backend.Application.Common.Paging;
using Backend.Domain.Collections;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Collections;

/// <summary>Searches the collections the signed-in caller has a grant on.</summary>
public static class SearchCollections
{
    /// <summary>The filters of the search.</summary>
    /// <param name="Search">A text the name contains, ignoring case; every collection when empty.</param>
    public sealed record Request(string? Search);

    /// <summary>One page of the collections found.</summary>
    /// <param name="Items">The collections of the page.</param>
    /// <param name="TotalCount">The number of collections found.</param>
    /// <param name="Offset">The number of collections skipped before the page.</param>
    /// <param name="Limit">The maximum number of collections of the page.</param>
    public sealed record Response(IReadOnlyList<Item> Items, int TotalCount, int Offset, int Limit);

    /// <summary>A collection found.</summary>
    /// <param name="Id">The identifier of the collection.</param>
    /// <param name="Name">The name, unique in the tenant.</param>
    /// <param name="Description">What the collection holds, if given.</param>
    /// <param name="Access">The level of access of the caller.</param>
    /// <param name="CreatedAt">When the collection was created.</param>
    /// <param name="UpdatedAt">When the collection was last changed.</param>
    /// <param name="Version">The row version, sent back with an update.</param>
    public sealed record Item(
        Guid Id,
        string Name,
        string? Description,
        GrantLevel Access,
        DateTimeOffset CreatedAt,
        DateTimeOffset UpdatedAt,
        uint Version);

    /// <summary>Returns one page of the collections that match the filters.</summary>
    /// <param name="request">The filters.</param>
    /// <param name="sender">Sends the query.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <param name="offset">The number of collections to skip.</param>
    /// <param name="limit">The maximum number of collections to return.</param>
    /// <param name="sort">The order of the collections.</param>
    /// <returns>The page of collections, or the invalid fields.</returns>
    public static async Task<Results<Ok<Response>, ProblemHttpResult>> HandleAsync(
        Request request,
        ISender sender,
        HttpContext httpContext,
        CancellationToken cancellationToken,
        int offset = PageRequest.DefaultOffset,
        int limit = PageRequest.DefaultLimit,
        CollectionSort sort = SearchCollectionsQuery.DefaultSort)
    {
        var result = await sender.Send(
            new SearchCollectionsQuery(request.Search, new PageRequest(offset, limit), sort), cancellationToken);
        if (!result.IsSuccess)
        {
            return ErrorResults.Problem(result.Error, httpContext);
        }

        var page = result.Value;
        return TypedResults.Ok(new Response(page.Items.Select(ToItem).ToList(), page.TotalCount, page.Offset, page.Limit));
    }

    private static Item ToItem(CollectionDto collection) =>
        new(collection.Id, collection.Name, collection.Description, collection.Access, collection.CreatedAt,
            collection.UpdatedAt, collection.Version);
}
