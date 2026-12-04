using Backend.Application.Common.Paging;
using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Conversations.SearchConversations;

/// <summary>Searches the conversations of the current user.</summary>
/// <param name="Search">A text the title contains, ignoring case; every conversation when empty.</param>
/// <param name="Page">The page of results to return.</param>
/// <param name="Sort">The order of the results.</param>
public sealed record SearchConversationsQuery(string? Search, PageRequest Page, ConversationSort Sort = SearchConversationsQuery.DefaultSort)
    : IRequest<Result<PagedResult<ConversationDto>>>, IPagedQuery
{
    public const ConversationSort DefaultSort = ConversationSort.UpdatedAtDesc;
}
