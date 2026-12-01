using Backend.Api.Endpoints.Common;
using Backend.Application.Documents;
using Backend.Application.Documents.GetDocument;
using Backend.Domain.Collections;
using Backend.Domain.Documents;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Documents;

/// <summary>Returns a document of a collection the signed-in caller has a grant on.</summary>
public static class GetDocument
{
    /// <summary>The document.</summary>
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
    public sealed record Response(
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

    /// <summary>Reads the document.</summary>
    /// <param name="id">The identifier of the document.</param>
    /// <param name="sender">Sends the query.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The document; not found when it does not exist or the caller has no grant on its collection.</returns>
    public static async Task<Results<Ok<Response>, ProblemHttpResult>> HandleAsync(
        Guid id, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetDocumentQuery(id), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(ToResponse(result.Value)) : ErrorResults.Problem(result.Error, httpContext);
    }

    private static Response ToResponse(DocumentDto document) =>
        new(document.Id, document.CollectionId, document.Name, document.Format, document.SizeBytes, document.Status,
            document.FailureReason, document.Access, document.CreatedAt, document.UpdatedAt, document.Version);
}
