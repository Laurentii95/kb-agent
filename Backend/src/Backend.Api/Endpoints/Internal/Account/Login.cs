using Backend.Api.Endpoints.Common;
using Backend.Application.Accounts.Login;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Account;

/// <summary>Signs the user in with the authentication cookie; the client then reads the session, which also renews its antiforgery token.</summary>
public static class Login
{
    /// <summary>The credentials of the account.</summary>
    /// <param name="Email">The email address.</param>
    /// <param name="Password">The password.</param>
    public sealed record Request(string Email, string Password)
    {
        public override string ToString() => nameof(Request);
    }

    /// <summary>Signs in, in the oldest tenant of the user.</summary>
    /// <param name="request">The credentials.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>No content with the authentication cookie, or the error of the credentials.</returns>
    public static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new LoginCommand(request.Email, request.Password), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : ErrorResults.Problem(result.Error, httpContext);
    }
}
