using Backend.Api.Endpoints.Common;
using Backend.Application.Accounts.ResendEmailConfirmation;
using Backend.Domain.Accounts;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Account;

/// <summary>Sends the email confirmation link again.</summary>
public static class ResendEmailConfirmation
{
    /// <summary>The account to confirm.</summary>
    /// <param name="Email">The email address of the account.</param>
    /// <param name="App">The app the request comes from, which the emailed link leads to.</param>
    public sealed record Request(string Email, ClientApp App);

    /// <summary>Sends a new confirmation link when the address belongs to an unconfirmed account, with the same response in every case.</summary>
    /// <param name="request">The account to confirm.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>No content, or the invalid fields.</returns>
    public static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ResendEmailConfirmationCommand(request.Email, request.App), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : ErrorResults.Problem(result.Error, httpContext);
    }
}
