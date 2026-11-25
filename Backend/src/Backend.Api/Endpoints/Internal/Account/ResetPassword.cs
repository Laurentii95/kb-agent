using Backend.Api.Endpoints.Common;
using Backend.Application.Accounts.ResetPassword;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Account;

/// <summary>Sets a new password with the values of the emailed reset link.</summary>
public static class ResetPassword
{
    /// <summary>The values of the reset link and the new password.</summary>
    /// <param name="UserId">The account.</param>
    /// <param name="Token">The reset token.</param>
    /// <param name="NewPassword">The new password.</param>
    public sealed record Request(Guid UserId, string Token, string NewPassword)
    {
        public override string ToString() => nameof(Request);
    }

    /// <summary>Sets the new password.</summary>
    /// <param name="request">The values of the reset link and the new password.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>No content, the invalid fields, or the error of a link that is not valid or has expired.</returns>
    public static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new ResetPasswordCommand(request.UserId, request.Token, request.NewPassword), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : ErrorResults.Problem(result.Error, httpContext);
    }
}
