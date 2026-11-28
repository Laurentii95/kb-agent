using Backend.Api.Endpoints.Common;
using Backend.Application.Profile.GetProfile;
using Backend.Domain.Accounts;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Profile;

/// <summary>Returns the profile of the signed-in caller.</summary>
public static class GetProfile
{
    /// <summary>The profile of the user.</summary>
    /// <param name="Email">The email address of the user.</param>
    /// <param name="Language">The language of the UI and of the emails.</param>
    /// <param name="Theme">The color theme of the UI.</param>
    /// <param name="TwoFactorEnabled">Whether signing in also requires an authenticator or recovery code.</param>
    /// <param name="RecoveryCodesLeft">The recovery codes not used yet; none while two-factor authentication is disabled.</param>
    public sealed record Response(
        string Email, Language Language, Theme Theme, bool TwoFactorEnabled, int RecoveryCodesLeft);

    /// <summary>Reads the profile.</summary>
    /// <param name="sender">Sends the query.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The profile; forbidden when the account no longer exists.</returns>
    public static async Task<Results<Ok<Response>, ProblemHttpResult>> HandleAsync(
        ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetProfileQuery(), cancellationToken);
        if (!result.IsSuccess)
        {
            return ErrorResults.Problem(result.Error, httpContext);
        }

        var profile = result.Value;
        return TypedResults.Ok(new Response(
            profile.Email, profile.Language, profile.Theme, profile.TwoFactorEnabled, profile.RecoveryCodesLeft));
    }
}
