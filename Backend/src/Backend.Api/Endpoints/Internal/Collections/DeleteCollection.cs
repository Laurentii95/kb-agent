using Backend.Api.Endpoints.Common;
using Backend.Application.Collections.DeleteCollection;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Collections;

/// <summary>Deletes a collection the signed-in caller manages.</summary>
public static class DeleteCollection
{
    /// <summary>Deletes the collection and its grants.</summary>
    /// <param name="id">The identifier of the collection.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>No content; not found; forbidden without the manager grant.</returns>
    public static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        Guid id, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeleteCollectionCommand(id), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : ErrorResults.Problem(result.Error, httpContext);
    }
}
