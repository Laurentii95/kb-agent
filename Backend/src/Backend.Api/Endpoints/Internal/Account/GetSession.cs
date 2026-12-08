using Backend.Api.Endpoints.Common;
using Backend.Application.Accounts.GetSession;
using Backend.Domain.Accounts;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Account;

/// <summary>Returns the session of the caller; open to anonymous callers, so every client gets its antiforgery token here.</summary>
public static class GetSession
{
    /// <summary>The session of a signed-in user.</summary>
    /// <param name="UserId">The identifier of the user.</param>
    /// <param name="Email">The email address of the user.</param>
    /// <param name="Language">The language of the user.</param>
    /// <param name="Theme">The color theme of the user.</param>
    /// <param name="Tenant">The active tenant, or <see langword="null"/> when the user belongs to no tenant.</param>
    public sealed record Response(Guid UserId, string Email, Language Language, Theme Theme, ActiveTenant? Tenant);

    /// <summary>The tenant the session works in.</summary>
    /// <param name="Id">The identifier of the tenant.</param>
    /// <param name="Name">The name of the tenant.</param>
    /// <param name="Role">The role of the user in the tenant.</param>
    public sealed record ActiveTenant(Guid Id, string Name, TenantRole Role);

    /// <summary>Reads the session.</summary>
    /// <param name="sender">Sends the query.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The session; no content for an anonymous caller; forbidden when the session is no longer valid.</returns>
    public static async Task<Results<Ok<Response>, NoContent, ProblemHttpResult>> HandleAsync(
        ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetSessionQuery(), cancellationToken);
        if (!result.IsSuccess)
        {
            return ErrorResults.Problem(result.Error, httpContext);
        }

        return result.Value is { } session
            ? TypedResults.Ok(new Response(
                session.UserId, session.Email, session.Language, session.Theme,
                session.Tenant is { } tenant ? new ActiveTenant(tenant.Id, tenant.Name, tenant.Role) : null))
            : TypedResults.NoContent();
    }
}
