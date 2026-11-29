using Backend.Api.Endpoints.Common;
using Backend.Application.Collections;
using Backend.Application.Collections.CreateCollection;
using Backend.Domain.Collections;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Collections;

/// <summary>Creates a collection managed by the signed-in caller.</summary>
public static class CreateCollection
{
    /// <summary>The new collection.</summary>
    /// <param name="Name">The name, unique in the tenant ignoring case.</param>
    /// <param name="Description">What the collection holds, if given.</param>
    public sealed record Request(string Name, string? Description);

    /// <summary>The created collection.</summary>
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

    /// <summary>Creates the collection.</summary>
    /// <param name="request">The new collection.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The created collection; the invalid fields; forbidden for a member of the tenant; a conflict when the name is taken.</returns>
    public static async Task<Results<CreatedAtRoute<Response>, ProblemHttpResult>> HandleAsync(
        Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new CreateCollectionCommand(request.Name, request.Description), cancellationToken);
        if (!result.IsSuccess)
        {
            return ErrorResults.Problem(result.Error, httpContext);
        }

        var collection = result.Value;
        return TypedResults.CreatedAtRoute(ToResponse(collection), nameof(GetCollection), new { id = collection.Id });
    }

    private static Response ToResponse(CollectionDto collection) =>
        new(collection.Id, collection.Name, collection.Description, collection.Access, collection.CreatedAt,
            collection.UpdatedAt, collection.Version);
}
