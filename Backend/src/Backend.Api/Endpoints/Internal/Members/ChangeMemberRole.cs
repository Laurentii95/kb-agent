using Backend.Api.Endpoints.Common;
using Backend.Application.Members.ChangeMemberRole;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Members;

/// <summary>Changes the role of a member of the active tenant.</summary>
public static class ChangeMemberRole
{
    /// <summary>The new role of the member.</summary>
    /// <param name="Role">The role: administrator or member.</param>
    public sealed record Request(TenantRole Role);

    /// <summary>Changes the role of the member.</summary>
    /// <param name="id">The membership.</param>
    /// <param name="request">The new role.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>No content; the invalid fields; forbidden unless the caller is an owner or an administrator; not found; a conflict when the member is the owner or the caller.</returns>
    public static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        Guid id, Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ChangeMemberRoleCommand(id, request.Role), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : ErrorResults.Problem(result.Error, httpContext);
    }
}
