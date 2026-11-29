using Backend.Api.Endpoints.Common;
using Backend.Application.Accounts.RequestPasswordReset;
using Backend.Domain.Accounts;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Account;

/// <summary>Emails a link to choose a new password.</summary>
public static class RequestPasswordReset
{
    /// <summary>The account whose password is forgotten.</summary>
    /// <param name="Email">The email address of the account.</param>
    /// <param name="App">The app the request comes from, which the emailed link leads to.</param>
    public sealed record Request(string Email, ClientApp App);

    /// <summary>Emails the reset link when the address belongs to an account, with the same response in every case.</summary>
    /// <param name="request">The account.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>No content, or the invalid fields.</returns>
    public static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RequestPasswordResetCommand(request.Email, request.App), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : ErrorResults.Problem(result.Error, httpContext);
    }
}
