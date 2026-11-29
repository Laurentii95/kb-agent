using Backend.Application.Common.Paging;
using Backend.Domain.Common;
using Backend.Domain.Documents;
using MediatR;

namespace Backend.Application.Documents.SearchDocuments;

/// <summary>Searches the documents of a collection the current user has a grant on.</summary>
/// <param name="CollectionId">The collection whose documents are searched.</param>
/// <param name="Status">The statuses the documents are in, any of them; every status when empty.</param>
/// <param name="Search">A text the name contains, ignoring case; every document when empty.</param>
/// <param name="Page">The page of results to return.</param>
/// <param name="Sort">The order of the results.</param>
public sealed record SearchDocumentsQuery(
    Guid CollectionId,
    IReadOnlyList<DocumentStatus>? Status,
    string? Search,
    PageRequest Page,
    DocumentSort Sort = SearchDocumentsQuery.DefaultSort)
    : IRequest<Result<PagedResult<DocumentDto>>>, IPagedQuery
{
    public const DocumentSort DefaultSort = DocumentSort.CreatedAtDesc;
}
