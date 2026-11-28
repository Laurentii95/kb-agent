using Backend.Api.Endpoints.Common;
using Backend.Application.Profile.EnableTwoFactor;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Profile;

/// <summary>Enables two-factor authentication of the signed-in caller with a code of the authenticator app just set up.</summary>
public static class EnableTwoFactor
{
    /// <summary>The proof that the authenticator app holds the key.</summary>
    /// <param name="Code">The code shown by the authenticator app.</param>
    public sealed record Request(string Code)
    {
        public override string ToString() => nameof(Request);
    }

    /// <summary>The recovery codes, shown only this once.</summary>
    /// <param name="RecoveryCodes">The codes that replace the authenticator app when it is not at hand, each usable once.</param>
    public sealed record Response(IReadOnlyList<string> RecoveryCodes)
    {
        public override string ToString() => nameof(Response);
    }

    /// <summary>Enables two-factor authentication.</summary>
    /// <param name="request">The code of the authenticator app.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The recovery codes, with the renewed session cookie; the error of a wrong code; a conflict when two-factor
    /// authentication is already enabled.
    /// </returns>
    public static async Task<Results<Ok<Response>, ProblemHttpResult>> HandleAsync(
        Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new EnableTwoFactorCommand(request.Code), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(new Response(result.Value)) : ErrorResults.Problem(result.Error, httpContext);
    }
}
