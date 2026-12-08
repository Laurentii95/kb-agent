using Backend.Application.Common.Abstractions;
using Backend.Application.Common.Paging;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using MediatR;
using Microsoft.Extensions.Options;

namespace Backend.Application.Llm.SearchLlmModels;

/// <summary>Returns one page of the models the current user can use in the chat, marking their default model.</summary>
public sealed class SearchLlmModelsHandler : IRequestHandler<SearchLlmModelsQuery, Result<PagedResult<UsableLlmModelDto>>>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    private readonly LlmModelCatalogOptions _catalog;

    public SearchLlmModelsHandler(ICurrentUser currentUser, IAppDbContext dbContext, IOptions<LlmModelCatalogOptions> catalog)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
        _catalog = catalog.Value;
    }

    public async Task<Result<PagedResult<UsableLlmModelDto>>> Handle(SearchLlmModelsQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { UserId: { } userId, TenantId: not null })
        {
            return AccountErrors.SessionInvalid;
        }

        var models = await _dbContext.AccessibleLlmModelsAsync(userId, _catalog.Models, cancellationToken);
        return Sort(models.Usable, request.Sort)
            .Select(model => new UsableLlmModelDto(
                model.Id, model.Provider, model.DisplayName, model.Category, model.Id == models.DefaultModelId))
            .ToList()
            .ToPagedResult(request.Page);
    }

    private static IEnumerable<LlmModelOptions> Sort(IEnumerable<LlmModelOptions> models, LlmModelSort sort)
    {
        var sorted = sort switch
        {
            LlmModelSort.DisplayNameAsc => models.OrderBy(model => model.DisplayName, StringComparer.CurrentCultureIgnoreCase),
            _ => models.OrderBy(model => model.Category).ThenBy(model => model.DisplayName, StringComparer.CurrentCultureIgnoreCase),
        };
        return sorted.ThenBy(model => model.Id, StringComparer.Ordinal);
    }
}
