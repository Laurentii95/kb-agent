using Backend.Api.Endpoints.Common;
using Backend.Application.Profile.RenewRecoveryCodes;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Profile;

/// <summary>Replaces the recovery codes of the signed-in caller with a new set, confirmed with their current password.</summary>
public static class RenewRecoveryCodes
{
    /// <summary>The confirmation of the change.</summary>
    /// <param name="Password">The current password of the user.</param>
    public sealed record Request(string Password)
    {
        public override string ToString() => nameof(Request);
    }

    /// <summary>The new recovery codes, shown only this once.</summary>
    /// <param name="RecoveryCodes">The codes that replace the authenticator app when it is not at hand, each usable once.</param>
    public sealed record Response(IReadOnlyList<string> RecoveryCodes)
    {
        public override string ToString() => nameof(Response);
    }

    /// <summary>Renews the recovery codes.</summary>
    /// <param name="request">The current password.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The new recovery codes; the error of a wrong password; a conflict when two-factor authentication is not enabled.
    /// </returns>
    public static async Task<Results<Ok<Response>, ProblemHttpResult>> HandleAsync(
        Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RenewRecoveryCodesCommand(request.Password), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(new Response(result.Value)) : ErrorResults.Problem(result.Error, httpContext);
    }
}
