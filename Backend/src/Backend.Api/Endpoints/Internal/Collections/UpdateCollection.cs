using Backend.Api.Endpoints.Common;
using Backend.Application.Collections;
using Backend.Application.Collections.UpdateCollection;
using Backend.Domain.Collections;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Collections;

/// <summary>Replaces the name and the description of a collection the signed-in caller manages.</summary>
public static class UpdateCollection
{
    /// <summary>The complete record of the collection.</summary>
    /// <param name="Name">The new name, unique in the tenant ignoring case.</param>
    /// <param name="Description">The new description, if any.</param>
    /// <param name="Version">The row version read with the collection.</param>
    public sealed record Request(string Name, string? Description, uint Version);

    /// <summary>The updated collection.</summary>
    /// <param name="Id">The identifier of the collection.</param>
    /// <param name="Name">The name, unique in the tenant.</param>
    /// <param name="Description">What the collection holds, if given.</param>
    /// <param name="Access">The level of access of the caller.</param>
    /// <param name="CreatedAt">When the collection was created.</param>
    /// <param name="UpdatedAt">When the collection was last changed.</param>
    /// <param name="Version">The new row version, sent back with the next update.</param>
    public sealed record Response(
        Guid Id,
        string Name,
        string? Description,
        GrantLevel Access,
        DateTimeOffset CreatedAt,
        DateTimeOffset UpdatedAt,
        uint Version);

    /// <summary>Saves the collection.</summary>
    /// <param name="id">The identifier of the collection.</param>
    /// <param name="request">The complete record of the collection.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The updated collection; the invalid fields; not found; forbidden without the manager grant; a conflict when the name is taken or the collection changed meanwhile.</returns>
    public static async Task<Results<Ok<Response>, ProblemHttpResult>> HandleAsync(
        Guid id, Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new UpdateCollectionCommand(id, request.Name, request.Description, request.Version), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(ToResponse(result.Value)) : ErrorResults.Problem(result.Error, httpContext);
    }

    private static Response ToResponse(CollectionDto collection) =>
        new(collection.Id, collection.Name, collection.Description, collection.Access, collection.CreatedAt,
            collection.UpdatedAt, collection.Version);
}
