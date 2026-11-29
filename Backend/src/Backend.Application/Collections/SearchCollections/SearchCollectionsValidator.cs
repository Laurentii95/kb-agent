using Backend.Application.Common.Paging;
using Backend.Domain.Common;
using FluentValidation;

namespace Backend.Application.Collections.SearchCollections;

/// <summary>Validates the page and the sort order of a search of collections.</summary>
public sealed class SearchCollectionsValidator : AbstractValidator<SearchCollectionsQuery>
{
    public SearchCollectionsValidator()
    {
        this.AddPageRules();
        RuleFor(query => query.Sort).IsInEnum().WithErrorCode(CommonErrors.SortInvalidCode);
    }
}
