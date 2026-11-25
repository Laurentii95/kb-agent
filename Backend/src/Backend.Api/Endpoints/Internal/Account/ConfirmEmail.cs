using Backend.Api.Endpoints.Common;
using Backend.Application.Accounts.ConfirmEmail;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Account;

/// <summary>Confirms the email address of an account with the values of the confirmation link.</summary>
public static class ConfirmEmail
{
    /// <summary>The values of the confirmation link.</summary>
    /// <param name="UserId">The account.</param>
    /// <param name="Token">The confirmation token.</param>
    public sealed record Request(Guid UserId, string Token)
    {
        public override string ToString() => nameof(Request);
    }

    /// <summary>Confirms the email address, so its owner can sign in.</summary>
    /// <param name="request">The values of the confirmation link.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>No content, or the error of a link that is not valid or has expired.</returns>
    public static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ConfirmEmailCommand(request.UserId, request.Token), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : ErrorResults.Problem(result.Error, httpContext);
    }
}
