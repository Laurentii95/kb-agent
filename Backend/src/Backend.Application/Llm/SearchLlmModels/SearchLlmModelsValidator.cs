using Backend.Application.Common.Paging;
using Backend.Domain.Common;
using FluentValidation;

namespace Backend.Application.Llm.SearchLlmModels;

/// <summary>Validates the page and the sort order of a search of the models the user can use.</summary>
public sealed class SearchLlmModelsValidator : AbstractValidator<SearchLlmModelsQuery>
{
    public SearchLlmModelsValidator()
    {
        this.AddPageRules();
        RuleFor(query => query.Sort).IsInEnum().WithErrorCode(CommonErrors.SortInvalidCode);
    }
}
