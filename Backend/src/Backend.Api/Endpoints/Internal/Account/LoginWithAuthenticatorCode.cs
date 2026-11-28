using Backend.Api.Endpoints.Common;
using Backend.Application.Accounts.LoginWithAuthenticatorCode;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Account;

/// <summary>
/// Completes the two-factor step of a sign-in with an authenticator code; the client then reads the session, which also
/// renews its antiforgery token.
/// </summary>
public static class LoginWithAuthenticatorCode
{
    /// <summary>The second factor.</summary>
    /// <param name="Code">The code shown by the authenticator app.</param>
    public sealed record Request(string Code)
    {
        public override string ToString() => nameof(Request);
    }

    /// <summary>Signs in, in the oldest tenant of the user of the pending two-factor step.</summary>
    /// <param name="request">The second factor.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>No content with the authentication cookie; the error of the code or of an expired step.</returns>
    public static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new LoginWithAuthenticatorCodeCommand(request.Code), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : ErrorResults.Problem(result.Error, httpContext);
    }
}
