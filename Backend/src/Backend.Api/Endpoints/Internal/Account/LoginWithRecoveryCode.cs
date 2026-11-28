using Backend.Api.Endpoints.Common;
using Backend.Application.Accounts.LoginWithRecoveryCode;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Account;

/// <summary>
/// Completes the two-factor step of a sign-in with a recovery code; the client then reads the session, which also
/// renews its antiforgery token.
/// </summary>
public static class LoginWithRecoveryCode
{
    /// <summary>The second factor.</summary>
    /// <param name="RecoveryCode">One of the recovery codes, used up by this sign-in.</param>
    public sealed record Request(string RecoveryCode)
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
        var result = await sender.Send(new LoginWithRecoveryCodeCommand(request.RecoveryCode), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : ErrorResults.Problem(result.Error, httpContext);
    }
}
