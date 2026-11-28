using Backend.Api.Endpoints.Common;
using Backend.Application.Accounts.Login;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Account;

/// <summary>
/// Signs the user in with the authentication cookie, or starts the two-factor step; once signed in, the client reads the
/// session, which also renews its antiforgery token.
/// </summary>
public static class Login
{
    /// <summary>The credentials of the account.</summary>
    /// <param name="Email">The email address.</param>
    /// <param name="Password">The password.</param>
    public sealed record Request(string Email, string Password)
    {
        public override string ToString() => nameof(Request);
    }

    /// <summary>The outcome of valid credentials.</summary>
    /// <param name="TwoFactorRequired">Whether an authenticator or recovery code must be sent before the user is signed in.</param>
    public sealed record Response(bool TwoFactorRequired);

    /// <summary>Signs in, in the oldest tenant of the user, or starts the two-factor step.</summary>
    /// <param name="request">The credentials.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The outcome, with the authentication cookie or the cookie of the two-factor step; the error of the credentials.
    /// </returns>
    public static async Task<Results<Ok<Response>, ProblemHttpResult>> HandleAsync(
        Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new LoginCommand(request.Email, request.Password), cancellationToken);
        return result.IsSuccess
            ? TypedResults.Ok(new Response(result.Value.TwoFactorRequired))
            : ErrorResults.Problem(result.Error, httpContext);
    }
}
