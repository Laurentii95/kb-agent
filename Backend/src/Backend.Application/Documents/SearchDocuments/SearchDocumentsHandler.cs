using Backend.Application.Collections;
using Backend.Application.Common.Abstractions;
using Backend.Application.Common.Paging;
using Backend.Domain.Accounts;
using Backend.Domain.Collections;
using Backend.Domain.Common;
using Backend.Domain.Documents;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Documents.SearchDocuments;

/// <summary>Returns one page of the documents of a collection the current user has a grant on, filtered and sorted.</summary>
public sealed class SearchDocumentsHandler : IRequestHandler<SearchDocumentsQuery, Result<PagedResult<DocumentDto>>>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    public SearchDocumentsHandler(ICurrentUser currentUser, IAppDbContext dbContext)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
    }

    public async Task<Result<PagedResult<DocumentDto>>> Handle(
        SearchDocumentsQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { UserId: { } userId, TenantId: not null })
        {
            return AccountErrors.SessionInvalid;
        }

        if (!await _dbContext.ReadableBy(userId).AnyAsync(readable => readable.Collection.Id == request.CollectionId, cancellationToken))
        {
            return CollectionErrors.NotFound;
        }

        var query = _dbContext.ReadableDocumentsBy(userId)
            .AsNoTracking()
            .Where(readable => readable.Document.CollectionId == request.CollectionId);
        var page = await Sort(Filter(query, request), request.Sort).ToPagedResultAsync(request.Page, cancellationToken);
        return new PagedResult<DocumentDto>(
            page.Items.Select(readable => DocumentDto.From(readable.Document, readable.Access)).ToList(),
            page.TotalCount,
            page.Offset,
            page.Limit);
    }

    private static IQueryable<ReadableDocument> Filter(IQueryable<ReadableDocument> query, SearchDocumentsQuery request)
    {
        if (request.Status is { Count: > 0 } statuses)
        {
            query = query.Where(readable => statuses.Contains(readable.Document.Status));
        }

        if (string.IsNullOrWhiteSpace(request.Search))
        {
            return query;
        }

        var text = request.Search.Trim().ToLowerInvariant();
        return query.Where(readable => readable.Document.Name.ToLower().Contains(text));
    }

    private static IQueryable<ReadableDocument> Sort(IQueryable<ReadableDocument> query, DocumentSort sort)
    {
        var sorted = sort switch
        {
            DocumentSort.CreatedAtAsc => query.OrderBy(readable => readable.Document.CreatedAt),
            DocumentSort.NameAsc => query.OrderBy(readable => readable.Document.Name),
            DocumentSort.NameDesc => query.OrderByDescending(readable => readable.Document.Name),
            _ => query.OrderByDescending(readable => readable.Document.CreatedAt),
        };
        return sorted.ThenBy(readable => readable.Document.Id);
    }
}
