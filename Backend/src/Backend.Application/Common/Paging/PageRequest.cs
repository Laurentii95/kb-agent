namespace Backend.Application.Common.Paging;

/// <summary>The page of a search: how many results to skip and how many to return.</summary>
public sealed record PageRequest
{
    public const int DefaultOffset = 0;

    public const int DefaultLimit = 50;

    public const int MaxLimit = 200;

    private readonly int _offset;

    private readonly int _limit;

    /// <summary>Creates a page request.</summary>
    /// <param name="offset">The number of results skipped, from zero.</param>
    /// <param name="limit">The maximum number of results returned.</param>
    public PageRequest(int offset, int limit)
    {
        _offset = offset;
        _limit = limit;
    }

    /// <summary>The number of results skipped, from zero.</summary>
    public int Offset => _offset;

    /// <summary>The maximum number of results returned.</summary>
    public int Limit => _limit;

    /// <summary>The number of the page, from one, for clients that think in pages of <see cref="Limit"/> results.</summary>
    public int PageNumber => (_offset / _limit) + 1;

    /// <summary>Creates the page request of a numbered page.</summary>
    /// <param name="pageNumber">The number of the page, from one.</param>
    /// <param name="pageSize">The number of results of every page.</param>
    /// <returns>The page request that returns that page.</returns>
    public static PageRequest FromPage(int pageNumber, int pageSize) => new((pageNumber - 1) * pageSize, pageSize);
}
