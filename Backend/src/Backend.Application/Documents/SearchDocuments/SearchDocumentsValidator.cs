using Backend.Application.Common.Paging;
using Backend.Domain.Common;
using Backend.Domain.Documents;
using FluentValidation;

namespace Backend.Application.Documents.SearchDocuments;

/// <summary>Validates the status filter, the page and the sort order of a search of documents.</summary>
public sealed class SearchDocumentsValidator : AbstractValidator<SearchDocumentsQuery>
{
    public SearchDocumentsValidator()
    {
        this.AddPageRules();
        RuleFor(query => query.Sort).IsInEnum().WithErrorCode(CommonErrors.SortInvalidCode);
        RuleForEach(query => query.Status).IsInEnum().WithErrorCode(DocumentErrors.StatusInvalidCode);
    }
}
