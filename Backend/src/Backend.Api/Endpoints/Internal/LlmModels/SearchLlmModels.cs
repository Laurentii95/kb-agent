using Backend.Api.Endpoints.Common;
using Backend.Application.Common.Paging;
using Backend.Application.Llm.SearchLlmModels;
using Backend.Domain.Llm;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.LlmModels;

/// <summary>Searches the models the signed-in caller can use in the chat.</summary>
public static class SearchLlmModels
{
    /// <summary>One page of the models found.</summary>
    /// <param name="Items">The models of the page.</param>
    /// <param name="TotalCount">The number of models found.</param>
    /// <param name="Offset">The number of models skipped before the page.</param>
    /// <param name="Limit">The maximum number of models of the page.</param>
    public sealed record Response(IReadOnlyList<Item> Items, int TotalCount, int Offset, int Limit);

    /// <summary>A model the caller can use.</summary>
    /// <param name="Id">The catalog id of the model.</param>
    /// <param name="Provider">The provider that serves the model.</param>
    /// <param name="DisplayName">The product name of the model.</param>
    /// <param name="Category">What the model is for.</param>
    /// <param name="IsDefault">Whether new conversations start with this model.</param>
    public sealed record Item(string Id, LlmProvider Provider, string DisplayName, LlmModelCategory Category, bool IsDefault);

    /// <summary>Returns one page of the models the caller can use.</summary>
    /// <param name="sender">Sends the query.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <param name="offset">The number of models to skip.</param>
    /// <param name="limit">The maximum number of models to return.</param>
    /// <param name="sort">The order of the models.</param>
    /// <returns>The page of models, or the invalid fields.</returns>
    public static async Task<Results<Ok<Response>, ProblemHttpResult>> HandleAsync(
        ISender sender,
        HttpContext httpContext,
        CancellationToken cancellationToken,
        int offset = PageRequest.DefaultOffset,
        int limit = PageRequest.DefaultLimit,
        LlmModelSort sort = SearchLlmModelsQuery.DefaultSort)
    {
        var result = await sender.Send(new SearchLlmModelsQuery(new PageRequest(offset, limit), sort), cancellationToken);
        if (!result.IsSuccess)
        {
            return ErrorResults.Problem(result.Error, httpContext);
        }

        var page = result.Value;
        return TypedResults.Ok(new Response(page.Items.Select(ToItem).ToList(), page.TotalCount, page.Offset, page.Limit));
    }

    private static Item ToItem(UsableLlmModelDto model) =>
        new(model.Id, model.Provider, model.DisplayName, model.Category, model.IsDefault);
}
