using Backend.Api.Endpoints.Common;
using Backend.Application.Common.Paging;
using Backend.Application.Members;
using Backend.Application.Members.SearchMembers;
using Backend.Domain.Tenants;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Members;

/// <summary>Searches the members of the active tenant.</summary>
public static class SearchMembers
{
    /// <summary>The filters of the search.</summary>
    /// <param name="Role">The roles the members have, any of them; every role when empty.</param>
    /// <param name="Search">A text the email address contains, ignoring case; every member when empty.</param>
    public sealed record Request(IReadOnlyList<TenantRole>? Role, string? Search);

    /// <summary>One page of the members found.</summary>
    /// <param name="Items">The members of the page.</param>
    /// <param name="TotalCount">The number of members found.</param>
    /// <param name="Offset">The number of members skipped before the page.</param>
    /// <param name="Limit">The maximum number of members of the page.</param>
    public sealed record Response(IReadOnlyList<Item> Items, int TotalCount, int Offset, int Limit);

    /// <summary>A member found, with what the caller can do on it.</summary>
    /// <param name="Id">The identifier of the membership.</param>
    /// <param name="Email">The email address of the member.</param>
    /// <param name="Role">The role of the member in the tenant.</param>
    /// <param name="JoinedAt">When the member joined the tenant.</param>
    /// <param name="CanChangeRole">Whether the caller changes the role of the member.</param>
    /// <param name="CanRemove">Whether the caller removes the member from the tenant.</param>
    /// <param name="CanTransferOwnership">Whether the caller transfers the ownership of the tenant to the member.</param>
    /// <param name="CanChangeLlmAccess">Whether the caller changes the models the member can use and their usage limit.</param>
    public sealed record Item(
        Guid Id,
        string Email,
        TenantRole Role,
        DateTimeOffset JoinedAt,
        bool CanChangeRole,
        bool CanRemove,
        bool CanTransferOwnership,
        bool CanChangeLlmAccess);

    /// <summary>Returns one page of the members that match the filters.</summary>
    /// <param name="request">The filters.</param>
    /// <param name="sender">Sends the query.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <param name="offset">The number of members to skip.</param>
    /// <param name="limit">The maximum number of members to return.</param>
    /// <param name="sort">The order of the members.</param>
    /// <returns>The page of members; the invalid fields; forbidden unless the caller is an owner or an administrator.</returns>
    public static async Task<Results<Ok<Response>, ProblemHttpResult>> HandleAsync(
        Request request,
        ISender sender,
        HttpContext httpContext,
        CancellationToken cancellationToken,
        int offset = PageRequest.DefaultOffset,
        int limit = PageRequest.DefaultLimit,
        MemberSort sort = SearchMembersQuery.DefaultSort)
    {
        var result = await sender.Send(
            new SearchMembersQuery(request.Role, request.Search, new PageRequest(offset, limit), sort), cancellationToken);
        if (!result.IsSuccess)
        {
            return ErrorResults.Problem(result.Error, httpContext);
        }

        var page = result.Value;
        return TypedResults.Ok(new Response(page.Items.Select(ToItem).ToList(), page.TotalCount, page.Offset, page.Limit));
    }

    private static Item ToItem(MemberDto member) =>
        new(
            member.Id,
            member.Email,
            member.Role,
            member.JoinedAt,
            member.CanChangeRole,
            member.CanRemove,
            member.CanTransferOwnership,
            member.CanChangeLlmAccess);
}
