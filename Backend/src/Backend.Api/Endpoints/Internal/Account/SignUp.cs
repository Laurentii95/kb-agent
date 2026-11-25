using Backend.Api.Endpoints.Common;
using Backend.Application.Accounts.SignUp;
using Backend.Domain.Accounts;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Account;

/// <summary>Creates an account with its own workspace and sends the email confirmation link.</summary>
public static class SignUp
{
    /// <summary>A new account.</summary>
    /// <param name="Email">The email address, used to sign in.</param>
    /// <param name="Password">The password.</param>
    /// <param name="WorkspaceName">The name of the user's own workspace.</param>
    /// <param name="Language">The language of the user.</param>
    public sealed record Request(string Email, string Password, string WorkspaceName, Language Language)
    {
        public override string ToString() => nameof(Request);
    }

    /// <summary>Signs up; an address that already has an account gets an email instead, with the same response.</summary>
    /// <param name="request">The new account.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>No content, or the invalid fields.</returns>
    public static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new SignUpCommand(request.Email, request.Password, request.WorkspaceName, request.Language), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : ErrorResults.Problem(result.Error, httpContext);
    }
}
