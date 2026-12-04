using Backend.Api.Endpoints.Common;
using Backend.Application.Common.Paging;
using Backend.Application.Conversations;
using Backend.Application.Conversations.SearchConversations;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.Conversations;

/// <summary>Searches the conversations of the signed-in caller.</summary>
public static class SearchConversations
{
    /// <summary>The filters of the search.</summary>
    /// <param name="Search">A text the title contains, ignoring case; every conversation when empty.</param>
    public sealed record Request(string? Search);

    /// <summary>One page of the conversations found.</summary>
    /// <param name="Items">The conversations of the page.</param>
    /// <param name="TotalCount">The number of conversations found.</param>
    /// <param name="Offset">The number of conversations skipped before the page.</param>
    /// <param name="Limit">The maximum number of conversations of the page.</param>
    public sealed record Response(IReadOnlyList<Item> Items, int TotalCount, int Offset, int Limit);

    /// <summary>A conversation found, without its messages.</summary>
    /// <param name="Id">The identifier of the conversation.</param>
    /// <param name="Title">The beginning of its first question.</param>
    /// <param name="CreatedAt">When the conversation started.</param>
    /// <param name="UpdatedAt">When its last turn was added.</param>
    public sealed record Item(Guid Id, string Title, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

    /// <summary>Returns one page of the conversations that match the filters.</summary>
    /// <param name="request">The filters.</param>
    /// <param name="sender">Sends the query.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <param name="offset">The number of conversations to skip.</param>
    /// <param name="limit">The maximum number of conversations to return.</param>
    /// <param name="sort">The order of the conversations.</param>
    /// <returns>The page of conversations, or the invalid fields.</returns>
    public static async Task<Results<Ok<Response>, ProblemHttpResult>> HandleAsync(
        Request request,
        ISender sender,
        HttpContext httpContext,
        CancellationToken cancellationToken,
        int offset = PageRequest.DefaultOffset,
        int limit = PageRequest.DefaultLimit,
        ConversationSort sort = SearchConversationsQuery.DefaultSort)
    {
        var result = await sender.Send(
            new SearchConversationsQuery(request.Search, new PageRequest(offset, limit), sort), cancellationToken);
        if (!result.IsSuccess)
        {
            return ErrorResults.Problem(result.Error, httpContext);
        }

        var page = result.Value;
        return TypedResults.Ok(new Response(page.Items.Select(ToItem).ToList(), page.TotalCount, page.Offset, page.Limit));
    }

    private static Item ToItem(ConversationDto conversation) =>
        new(conversation.Id, conversation.Title, conversation.CreatedAt, conversation.UpdatedAt);
}
