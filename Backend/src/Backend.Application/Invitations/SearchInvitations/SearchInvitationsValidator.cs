using Backend.Application.Common.Paging;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using FluentValidation;

namespace Backend.Application.Invitations.SearchInvitations;

/// <summary>Validates the states, the page and the sort order of a search of invitations.</summary>
public sealed class SearchInvitationsValidator : AbstractValidator<SearchInvitationsQuery>
{
    public SearchInvitationsValidator()
    {
        this.AddPageRules();
        RuleForEach(query => query.Status).IsInEnum().WithErrorCode(InvitationErrors.StatusInvalidCode);
        RuleFor(query => query.Sort).IsInEnum().WithErrorCode(CommonErrors.SortInvalidCode);
    }
}
