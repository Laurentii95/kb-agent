using Backend.Application.Common.Abstractions;
using Backend.Application.Common.Paging;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Collections.SearchCollections;

/// <summary>Returns one page of the collections the current user has a grant on, filtered by name and sorted.</summary>
public sealed class SearchCollectionsHandler : IRequestHandler<SearchCollectionsQuery, Result<PagedResult<CollectionDto>>>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    public SearchCollectionsHandler(ICurrentUser currentUser, IAppDbContext dbContext)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
    }

    public async Task<Result<PagedResult<CollectionDto>>> Handle(
        SearchCollectionsQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { UserId: { } userId, TenantId: not null })
        {
            return AccountErrors.SessionInvalid;
        }

        var query = Filter(_dbContext.ReadableBy(userId).AsNoTracking(), request.Search);
        var page = await Sort(query, request.Sort).ToPagedResultAsync(request.Page, cancellationToken);
        return new PagedResult<CollectionDto>(
            page.Items.Select(readable => CollectionDto.From(readable.Collection, readable.Access)).ToList(),
            page.TotalCount,
            page.Offset,
            page.Limit);
    }

    private static IQueryable<ReadableCollection> Filter(IQueryable<ReadableCollection> query, string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return query;
        }

        var text = search.Trim().ToLowerInvariant();
        return query.Where(readable => readable.Collection.Name.ToLower().Contains(text));
    }

    private static IQueryable<ReadableCollection> Sort(IQueryable<ReadableCollection> query, CollectionSort sort)
    {
        var sorted = sort switch
        {
            CollectionSort.NameDesc => query.OrderByDescending(readable => readable.Collection.Name),
            CollectionSort.CreatedAtDesc => query.OrderByDescending(readable => readable.Collection.CreatedAt),
            CollectionSort.CreatedAtAsc => query.OrderBy(readable => readable.Collection.CreatedAt),
            _ => query.OrderBy(readable => readable.Collection.Name),
        };
        return sorted.ThenBy(readable => readable.Collection.Id);
    }
}
