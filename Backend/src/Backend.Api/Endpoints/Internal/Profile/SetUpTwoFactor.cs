using Backend.Api.Endpoints.Common;
using Backend.Application.Profile.SetUpTwoFactor;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Profile;

/// <summary>
/// Gives the signed-in caller a new authenticator key; two-factor authentication is enabled only once a code of the app
/// proves it holds the key.
/// </summary>
public static class SetUpTwoFactor
{
    /// <summary>What the user needs to add the account to an authenticator app.</summary>
    /// <param name="Key">The shared secret, for typing it into the app by hand.</param>
    /// <param name="AuthenticatorUri">The otpauth URI with the secret, the issuer and the account, shown as a QR code.</param>
    public sealed record Response(string Key, string AuthenticatorUri)
    {
        public override string ToString() => nameof(Response);
    }

    /// <summary>Creates the authenticator key.</summary>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The key, with the renewed session cookie; a conflict when two-factor authentication is already enabled.</returns>
    public static async Task<Results<Ok<Response>, ProblemHttpResult>> HandleAsync(
        ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SetUpTwoFactorCommand(), cancellationToken);
        return result.IsSuccess
            ? TypedResults.Ok(new Response(result.Value.Key, result.Value.AuthenticatorUri))
            : ErrorResults.Problem(result.Error, httpContext);
    }
}
