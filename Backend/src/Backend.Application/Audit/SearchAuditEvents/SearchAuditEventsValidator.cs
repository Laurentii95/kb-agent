using Backend.Application.Common.Paging;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using FluentValidation;

namespace Backend.Application.Audit.SearchAuditEvents;

/// <summary>Validates the actions, the time range, the page and the sort order of a search of audit events.</summary>
public sealed class SearchAuditEventsValidator : AbstractValidator<SearchAuditEventsQuery>
{
    public SearchAuditEventsValidator()
    {
        this.AddPageRules();
        RuleForEach(query => query.Action).IsInEnum().WithErrorCode(AuditErrors.ActionFilterInvalidCode);
        RuleFor(query => query.OccurredTo)
            .GreaterThan(query => query.OccurredFrom)
            .When(query => query.OccurredFrom is not null && query.OccurredTo is not null)
            .WithErrorCode(AuditErrors.OccurredRangeInvalidCode);
        RuleFor(query => query.Sort).IsInEnum().WithErrorCode(CommonErrors.SortInvalidCode);
    }
}
