using Backend.Application.Common.Paging;
using Backend.Domain.Common;
using FluentValidation;

namespace Backend.Application.Accounts.SearchUserTenants;

/// <summary>Validates the page and the sort order of a search of the tenants of the user.</summary>
public sealed class SearchUserTenantsValidator : AbstractValidator<SearchUserTenantsQuery>
{
    public SearchUserTenantsValidator()
    {
        this.AddPageRules();
        RuleFor(query => query.Sort).IsInEnum().WithErrorCode(CommonErrors.SortInvalidCode);
    }
}
