namespace Backend.Application.Common.Paging;

/// <summary>Takes one page of results already in memory.</summary>
public static class PagedEnumerableExtensions
{
    /// <summary>Takes one page of the results and counts all of them.</summary>
    /// <param name="results">The results, already sorted with the identifier as last sort key, so pages are stable.</param>
    /// <param name="page">The page to take.</param>
    /// <typeparam name="T">The type of the results.</typeparam>
    /// <returns>The results of the page and the total number of results.</returns>
    public static PagedResult<T> ToPagedResult<T>(this IReadOnlyCollection<T> results, PageRequest page) =>
        new(results.Skip(page.Offset).Take(page.Limit).ToList(), results.Count, page.Offset, page.Limit);
}
