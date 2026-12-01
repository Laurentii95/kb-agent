using Backend.Api.Endpoints.Common;
using Backend.Application.Common.Paging;
using Backend.Application.Documents;
using Backend.Application.Documents.SearchDocuments;
using Backend.Domain.Collections;
using Backend.Domain.Documents;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Documents;

/// <summary>Searches the documents of a collection the signed-in caller has a grant on.</summary>
public static class SearchDocuments
{
    /// <summary>The filters of the search.</summary>
    /// <param name="CollectionId">The collection whose documents are searched.</param>
    /// <param name="Status">The statuses the documents are in, any of them; every status when empty.</param>
    /// <param name="Search">A text the name contains, ignoring case; every document when empty.</param>
    public sealed record Request(Guid CollectionId, IReadOnlyList<DocumentStatus>? Status, string? Search);

    /// <summary>One page of the documents found.</summary>
    /// <param name="Items">The documents of the page.</param>
    /// <param name="TotalCount">The number of documents found.</param>
    /// <param name="Offset">The number of documents skipped before the page.</param>
    /// <param name="Limit">The maximum number of documents of the page.</param>
    public sealed record Response(IReadOnlyList<Item> Items, int TotalCount, int Offset, int Limit);

    /// <summary>A document found.</summary>
    /// <param name="Id">The identifier of the document.</param>
    /// <param name="CollectionId">The collection of the document.</param>
    /// <param name="Name">The name of the document.</param>
    /// <param name="Format">The format of the file.</param>
    /// <param name="SizeBytes">The size of the file.</param>
    /// <param name="Status">The stage of its ingestion.</param>
    /// <param name="FailureReason">Why the ingestion failed; null unless the document is failed.</param>
    /// <param name="Access">The level of access of the caller, through the collection.</param>
    /// <param name="CreatedAt">When the document was uploaded.</param>
    /// <param name="UpdatedAt">When the document was last changed.</param>
    /// <param name="Version">The row version, sent back with an update.</param>
    public sealed record Item(
        Guid Id,
        Guid CollectionId,
        string Name,
        DocumentFormat Format,
        long SizeBytes,
        DocumentStatus Status,
        DocumentFailureReason? FailureReason,
        GrantLevel Access,
        DateTimeOffset CreatedAt,
        DateTimeOffset UpdatedAt,
        uint Version);

    /// <summary>Returns one page of the documents that match the filters.</summary>
    /// <param name="request">The filters.</param>
    /// <param name="sender">Sends the query.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <param name="offset">The number of documents to skip.</param>
    /// <param name="limit">The maximum number of documents to return.</param>
    /// <param name="sort">The order of the documents.</param>
    /// <returns>The page of documents; the invalid fields; not found when the caller has no grant on the collection.</returns>
    public static async Task<Results<Ok<Response>, ProblemHttpResult>> HandleAsync(
        Request request,
        ISender sender,
        HttpContext httpContext,
        CancellationToken cancellationToken,
        int offset = PageRequest.DefaultOffset,
        int limit = PageRequest.DefaultLimit,
        DocumentSort sort = SearchDocumentsQuery.DefaultSort)
    {
        var result = await sender.Send(
            new SearchDocumentsQuery(request.CollectionId, request.Status, request.Search, new PageRequest(offset, limit), sort),
            cancellationToken);
        if (!result.IsSuccess)
        {
            return ErrorResults.Problem(result.Error, httpContext);
        }

        var page = result.Value;
        return TypedResults.Ok(new Response(page.Items.Select(ToItem).ToList(), page.TotalCount, page.Offset, page.Limit));
    }

    private static Item ToItem(DocumentDto document) =>
        new(document.Id, document.CollectionId, document.Name, document.Format, document.SizeBytes, document.Status,
            document.FailureReason, document.Access, document.CreatedAt, document.UpdatedAt, document.Version);
}
