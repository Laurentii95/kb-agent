using Backend.Api.Endpoints.Common;
using Backend.Application.Documents;
using Backend.Application.Documents.UploadDocument;
using Backend.Domain.Collections;
using Backend.Domain.Documents;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Endpoints.Internal.Documents;

/// <summary>Uploads a file as a new document of a collection the signed-in caller contributes to.</summary>
public static class UploadDocument
{
    /// <summary>The room left in an upload request for the multipart boundaries, headers and fields around the file.</summary>
    public const long MultipartOverheadBytes = 64 * 1024;

    /// <summary>The uploaded document, waiting for its ingestion.</summary>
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

    /// <summary>Stores the file and creates its document.</summary>
    /// <param name="collectionId">The collection the document is uploaded to.</param>
    /// <param name="file">The file, sent as multipart form data.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The created document; the invalid fields; not found when the caller has no grant on the collection; forbidden for a viewer.</returns>
    public static async Task<Results<CreatedAtRoute<Response>, ProblemHttpResult>> HandleAsync(
        [FromForm] Guid collectionId, IFormFile? file, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        await using var content = file?.OpenReadStream();
        var uploaded = file is not null && content is not null ? new UploadedFile(file.FileName, file.Length, content) : null;
        var result = await sender.Send(new UploadDocumentCommand(collectionId, uploaded), cancellationToken);
        if (!result.IsSuccess)
        {
            return ErrorResults.Problem(result.Error, httpContext);
        }

        var document = result.Value;
        return TypedResults.CreatedAtRoute(ToResponse(document), nameof(GetDocument), new { id = document.Id });
    }

    private static Response ToResponse(DocumentDto document) =>
        new(document.Id, document.CollectionId, document.Name, document.Format, document.SizeBytes, document.Status,
            document.FailureReason, document.Access, document.CreatedAt, document.UpdatedAt, document.Version);
}
