using Backend.Api.Endpoints.Common;
using Backend.Application.Documents.DeleteDocument;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Documents;

/// <summary>Deletes a document of a collection the signed-in caller contributes to.</summary>
public static class DeleteDocument
{
    /// <summary>Deletes the document and its file.</summary>
    /// <param name="id">The identifier of the document.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>No content; not found; forbidden for a viewer.</returns>
    public static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        Guid id, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeleteDocumentCommand(id), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : ErrorResults.Problem(result.Error, httpContext);
    }
}
