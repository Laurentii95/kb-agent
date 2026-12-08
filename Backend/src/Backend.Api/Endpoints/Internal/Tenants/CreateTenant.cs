using Backend.Api.Endpoints.Common;
using Backend.Application.Tenants.CreateTenant;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Tenants;

/// <summary>Creates a tenant owned by the signed-in caller and makes it the active tenant of the session.</summary>
public static class CreateTenant
{
    /// <summary>The new tenant.</summary>
    /// <param name="Name">The name of the tenant.</param>
    public sealed record Request(string Name);

    /// <summary>The created tenant, now the active tenant of the session.</summary>
    /// <param name="Id">The identifier of the tenant.</param>
    /// <param name="Name">The name of the tenant.</param>
    /// <param name="Role">The role of the caller in the tenant, its owner.</param>
    public sealed record Response(Guid Id, string Name, TenantRole Role);

    /// <summary>Creates the tenant; the session must then be read to renew the antiforgery token.</summary>
    /// <param name="request">The new tenant.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The created tenant; the invalid fields; a conflict when the caller already owns as many tenants as allowed.</returns>
    public static async Task<Results<Created<Response>, ProblemHttpResult>> HandleAsync(
        Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new CreateTenantCommand(request.Name), cancellationToken);
        if (!result.IsSuccess)
        {
            return ErrorResults.Problem(result.Error, httpContext);
        }

        var tenant = result.Value;
        return TypedResults.Created((string?)null, new Response(tenant.Id, tenant.Name, tenant.Role));
    }
}
