using Backend.Application.Common.Abstractions;
using Backend.Application.Common.Paging;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using Backend.Domain.Conversations;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Conversations.SearchConversations;

/// <summary>Returns one page of the conversations of the current user, filtered by title and sorted.</summary>
public sealed class SearchConversationsHandler : IRequestHandler<SearchConversationsQuery, Result<PagedResult<ConversationDto>>>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    public SearchConversationsHandler(ICurrentUser currentUser, IAppDbContext dbContext)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
    }

    public async Task<Result<PagedResult<ConversationDto>>> Handle(
        SearchConversationsQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { UserId: { } userId, TenantId: not null })
        {
            return AccountErrors.SessionInvalid;
        }

        var query = Filter(_dbContext.ConversationsOwnedBy(userId).AsNoTracking(), request.Search);
        var page = await Sort(query, request.Sort).ToPagedResultAsync(request.Page, cancellationToken);
        return new PagedResult<ConversationDto>(
            page.Items.Select(ConversationDto.From).ToList(), page.TotalCount, page.Offset, page.Limit);
    }

    private static IQueryable<Conversation> Filter(IQueryable<Conversation> query, string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return query;
        }

        var text = search.Trim().ToLowerInvariant();
        return query.Where(conversation => conversation.Title.ToLower().Contains(text));
    }

    private static IQueryable<Conversation> Sort(IQueryable<Conversation> query, ConversationSort sort)
    {
        var sorted = sort switch
        {
            ConversationSort.UpdatedAtAsc => query.OrderBy(conversation => conversation.UpdatedAt),
            _ => query.OrderByDescending(conversation => conversation.UpdatedAt),
        };
        return sorted.ThenBy(conversation => conversation.Id);
    }
}
