using Backend.Api.Endpoints.Common;
using Backend.Application.Common.Paging;
using Backend.Application.Invitations;
using Backend.Application.Invitations.SearchInvitations;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.TenantInvitations;

/// <summary>Searches the invitations to join the active tenant.</summary>
public static class SearchInvitations
{
    /// <summary>The filters of the search.</summary>
    /// <param name="Status">The states the invitations are in, any of them; every state when empty.</param>
    /// <param name="Search">A text the address contains, ignoring case; every invitation when empty.</param>
    public sealed record Request(IReadOnlyList<InvitationStatus>? Status, string? Search);

    /// <summary>One page of the invitations found.</summary>
    /// <param name="Items">The invitations of the page.</param>
    /// <param name="TotalCount">The number of invitations found.</param>
    /// <param name="Offset">The number of invitations skipped before the page.</param>
    /// <param name="Limit">The maximum number of invitations of the page.</param>
    public sealed record Response(IReadOnlyList<Item> Items, int TotalCount, int Offset, int Limit);

    /// <summary>An invitation found.</summary>
    /// <param name="Id">The identifier of the invitation.</param>
    /// <param name="Email">The invited address.</param>
    /// <param name="Role">The role the invited user receives.</param>
    /// <param name="Status">The state of the invitation now.</param>
    /// <param name="CreatedAt">When the invitation was sent.</param>
    /// <param name="ExpiresAt">When the invitation stops, or stopped, being valid.</param>
    public sealed record Item(
        Guid Id, string Email, TenantRole Role, InvitationStatus Status, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt);

    /// <summary>Returns one page of the invitations that match the filters.</summary>
    /// <param name="request">The filters.</param>
    /// <param name="sender">Sends the query.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <param name="offset">The number of invitations to skip.</param>
    /// <param name="limit">The maximum number of invitations to return.</param>
    /// <param name="sort">The order of the invitations.</param>
    /// <returns>The page of invitations; the invalid fields; forbidden unless the caller is an owner or an administrator.</returns>
    public static async Task<Results<Ok<Response>, ProblemHttpResult>> HandleAsync(
        Request request,
        ISender sender,
        HttpContext httpContext,
        CancellationToken cancellationToken,
        int offset = PageRequest.DefaultOffset,
        int limit = PageRequest.DefaultLimit,
        InvitationSort sort = SearchInvitationsQuery.DefaultSort)
    {
        var result = await sender.Send(
            new SearchInvitationsQuery(request.Status, request.Search, new PageRequest(offset, limit), sort), cancellationToken);
        if (!result.IsSuccess)
        {
            return ErrorResults.Problem(result.Error, httpContext);
        }

        var page = result.Value;
        return TypedResults.Ok(new Response(page.Items.Select(ToItem).ToList(), page.TotalCount, page.Offset, page.Limit));
    }

    private static Item ToItem(InvitationDto invitation) =>
        new(invitation.Id, invitation.Email, invitation.Role, invitation.Status, invitation.CreatedAt, invitation.ExpiresAt);
}
