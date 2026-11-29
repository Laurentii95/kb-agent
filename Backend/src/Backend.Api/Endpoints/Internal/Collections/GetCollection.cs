using Backend.Api.Endpoints.Common;
using Backend.Application.Collections;
using Backend.Application.Collections.GetCollection;
using Backend.Domain.Collections;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Collections;

/// <summary>Returns a collection the signed-in caller has a grant on.</summary>
public static class GetCollection
{
    /// <summary>The collection.</summary>
    /// <param name="Id">The identifier of the collection.</param>
    /// <param name="Name">The name, unique in the tenant.</param>
    /// <param name="Description">What the collection holds, if given.</param>
    /// <param name="Access">The level of access of the caller.</param>
    /// <param name="CreatedAt">When the collection was created.</param>
    /// <param name="UpdatedAt">When the collection was last changed.</param>
    /// <param name="Version">The row version, sent back with an update.</param>
    public sealed record Response(
        Guid Id,
        string Name,
        string? Description,
        GrantLevel Access,
        DateTimeOffset CreatedAt,
        DateTimeOffset UpdatedAt,
        uint Version);

    /// <summary>Reads the collection.</summary>
    /// <param name="id">The identifier of the collection.</param>
    /// <param name="sender">Sends the query.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The collection; not found when it does not exist or the caller has no grant on it.</returns>
    public static async Task<Results<Ok<Response>, ProblemHttpResult>> HandleAsync(
        Guid id, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCollectionQuery(id), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(ToResponse(result.Value)) : ErrorResults.Problem(result.Error, httpContext);
    }

    private static Response ToResponse(CollectionDto collection) =>
        new(collection.Id, collection.Name, collection.Description, collection.Access, collection.CreatedAt,
            collection.UpdatedAt, collection.Version);
}
