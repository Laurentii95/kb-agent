using Backend.Application.Info.GetInfo;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Info;

/// <summary>Returns the information about the running build.</summary>
public static class GetInfo
{
    /// <summary>Information about the running build.</summary>
    /// <param name="Version">The product version with the commit it was built from as SemVer build metadata.</param>
    public sealed record Response(string Version);

    /// <summary>Reads the information about the running build.</summary>
    /// <param name="sender">Sends the query.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The version of the running build.</returns>
    public static async Task<Ok<Response>> HandleAsync(ISender sender, CancellationToken cancellationToken)
    {
        var info = await sender.Send(new GetInfoQuery(), cancellationToken);
        return TypedResults.Ok(new Response(info.Version));
    }
}
