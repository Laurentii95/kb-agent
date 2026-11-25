using Backend.Api.Endpoints.Common;
using Backend.Application.Accounts.Logout;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Account;

/// <summary>Ends the session of the caller; the client then reads the session, which also renews its antiforgery token.</summary>
public static class Logout
{
    /// <summary>Signs out.</summary>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>No content, without the authentication cookie.</returns>
    public static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new LogoutCommand(), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : ErrorResults.Problem(result.Error, httpContext);
    }
}
