using Backend.Api.Endpoints.Common;
using Backend.Application.Accounts.SwitchTenant;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Account;

/// <summary>Makes another tenant of the signed-in user the active tenant of the session, issuing the authentication cookie again.</summary>
public static class SwitchTenant
{
    /// <summary>Switches the session to the tenant; the session must then be read to renew the antiforgery token.</summary>
    /// <param name="id">The tenant to work in.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>No content; not found when the user is not a member of the tenant.</returns>
    public static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        Guid id, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SwitchTenantCommand(id), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : ErrorResults.Problem(result.Error, httpContext);
    }
}
