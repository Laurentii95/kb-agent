using Backend.Application.Common.Paging;
using Backend.Domain.Common;
using FluentValidation;

namespace Backend.Application.Conversations.SearchConversations;

/// <summary>Validates the page and the sort order of a search of conversations.</summary>
public sealed class SearchConversationsValidator : AbstractValidator<SearchConversationsQuery>
{
    public SearchConversationsValidator()
    {
        this.AddPageRules();
        RuleFor(query => query.Sort).IsInEnum().WithErrorCode(CommonErrors.SortInvalidCode);
    }
}
