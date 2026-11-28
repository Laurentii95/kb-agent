using Backend.Api.Endpoints.Common;
using Backend.Application.Profile.UpdateProfile;
using Backend.Domain.Accounts;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Profile;

/// <summary>Changes the preferences of the signed-in caller; the session cookie is issued again with the new language.</summary>
public static class UpdateProfile
{
    /// <summary>The preferences of the user.</summary>
    /// <param name="Language">The language of the UI and of the emails.</param>
    /// <param name="Theme">The color theme of the UI.</param>
    public sealed record Request(Language Language, Theme Theme);

    /// <summary>Saves the preferences.</summary>
    /// <param name="request">The new preferences.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>No content with the renewed session cookie; the validation errors; forbidden when the account no longer exists.</returns>
    public static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new UpdateProfileCommand(request.Language, request.Theme), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : ErrorResults.Problem(result.Error, httpContext);
    }
}
