using Backend.Application.Common.Paging;
using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Llm.SearchLlmModels;

/// <summary>Searches the models the current user can use in the chat.</summary>
/// <param name="Page">The page of results to return.</param>
/// <param name="Sort">The order of the results.</param>
public sealed record SearchLlmModelsQuery(PageRequest Page, LlmModelSort Sort = SearchLlmModelsQuery.DefaultSort)
    : IRequest<Result<PagedResult<UsableLlmModelDto>>>, IPagedQuery
{
    public const LlmModelSort DefaultSort = LlmModelSort.CategoryAsc;
}
