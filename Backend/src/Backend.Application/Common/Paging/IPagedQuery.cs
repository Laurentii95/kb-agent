namespace Backend.Application.Common.Paging;

/// <summary>A search query that returns one page of its results.</summary>
public interface IPagedQuery
{
    /// <summary>The page to return.</summary>
    public PageRequest Page { get; }
}
