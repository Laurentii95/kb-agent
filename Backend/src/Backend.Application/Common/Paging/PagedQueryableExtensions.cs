using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Common.Paging;

/// <summary>Reads one page of the results of a database query.</summary>
public static class PagedQueryableExtensions
{
    /// <summary>Reads one page of the results and counts all of them.</summary>
    /// <param name="query">The query, already sorted with the identifier as last sort key, so pages are stable.</param>
    /// <param name="page">The page to read.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <typeparam name="T">The type of the results.</typeparam>
    /// <returns>The results of the page and the total number of results.</returns>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query, PageRequest page, CancellationToken cancellationToken)
    {
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.Skip(page.Offset).Take(page.Limit).ToListAsync(cancellationToken);
        return new PagedResult<T>(items, totalCount, page.Offset, page.Limit);
    }
}
