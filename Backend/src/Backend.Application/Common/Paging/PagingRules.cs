using Backend.Domain.Common;
using FluentValidation;

namespace Backend.Application.Common.Paging;

/// <summary>The validation rules shared by the search queries.</summary>
public static class PagingRules
{
    /// <summary>Requires an offset from zero and a limit from one to the maximum, reported on the fields of the query string.</summary>
    /// <param name="validator">The validator of the search query.</param>
    /// <typeparam name="T">The search query.</typeparam>
    public static void AddPageRules<T>(this AbstractValidator<T> validator)
        where T : IPagedQuery
    {
        validator.RuleFor(query => query.Page.Offset)
            .GreaterThanOrEqualTo(0)
            .WithErrorCode(CommonErrors.OffsetInvalidCode)
            .OverridePropertyName(nameof(PageRequest.Offset));
        validator.RuleFor(query => query.Page.Limit)
            .InclusiveBetween(1, PageRequest.MaxLimit)
            .WithErrorCode(CommonErrors.LimitInvalidCode)
            .OverridePropertyName(nameof(PageRequest.Limit));
    }
}
