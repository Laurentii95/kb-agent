using Backend.Api.Endpoints.Common;
using Backend.Application.Profile.DisableTwoFactor;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Profile;

/// <summary>Disables two-factor authentication of the signed-in caller, confirmed with their current password.</summary>
public static class DisableTwoFactor
{
    /// <summary>The confirmation of the change.</summary>
    /// <param name="Password">The current password of the user.</param>
    public sealed record Request(string Password)
    {
        public override string ToString() => nameof(Request);
    }

    /// <summary>Disables two-factor authentication.</summary>
    /// <param name="request">The current password.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// No content with the renewed session cookie; the error of a wrong password; a conflict when two-factor
    /// authentication is not enabled.
    /// </returns>
    public static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DisableTwoFactorCommand(request.Password), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : ErrorResults.Problem(result.Error, httpContext);
    }
}
