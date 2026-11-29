namespace Backend.Application.Common.Paging;

/// <summary>One page of the results of a search, with the total number of results.</summary>
/// <param name="Items">The results of the page.</param>
/// <param name="TotalCount">The number of results of the whole search.</param>
/// <param name="Offset">The number of results skipped before the page.</param>
/// <param name="Limit">The maximum number of results of the page.</param>
/// <typeparam name="T">The type of the results.</typeparam>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Offset, int Limit);
