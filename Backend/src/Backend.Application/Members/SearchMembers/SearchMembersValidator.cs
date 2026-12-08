using Backend.Application.Common.Paging;
using Backend.Domain.Common;
using Backend.Domain.Tenants;
using FluentValidation;

namespace Backend.Application.Members.SearchMembers;

/// <summary>Validates the roles, the page and the sort order of a search of members.</summary>
public sealed class SearchMembersValidator : AbstractValidator<SearchMembersQuery>
{
    public SearchMembersValidator()
    {
        this.AddPageRules();
        RuleForEach(query => query.Role).IsInEnum().WithErrorCode(MembershipErrors.RoleFilterInvalidCode);
        RuleFor(query => query.Sort).IsInEnum().WithErrorCode(CommonErrors.SortInvalidCode);
    }
}
