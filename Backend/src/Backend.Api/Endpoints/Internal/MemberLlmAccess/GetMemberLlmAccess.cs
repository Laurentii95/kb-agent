using Backend.Api.Endpoints.Common;
using Backend.Application.Llm.GetMemberLlmAccess;
using Backend.Domain.Llm;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.MemberLlmAccess;

/// <summary>Returns the models a member of the active tenant can use and their monthly usage limit.</summary>
public static class GetMemberLlmAccess
{
    /// <summary>The model access of the member.</summary>
    /// <param name="MembershipId">The membership.</param>
    /// <param name="AllModels">Whether the member can use every model of the tenant.</param>
    /// <param name="Providers">The providers whose models the member can use.</param>
    /// <param name="Categories">The categories whose models the member can use.</param>
    /// <param name="ModelIds">The catalog ids of the single models the member can use.</param>
    /// <param name="MonthlyLimitUsd">The estimated cost of the models the member may spend in a calendar month, in US dollars; none for no limit of their own.</param>
    /// <param name="Month">The first day of the current month, in UTC.</param>
    /// <param name="SpentUsd">The estimated cost the member spent in the current month, in US dollars.</param>
    /// <param name="Models">The models the tenant can use, to choose from.</param>
    public sealed record Response(
        Guid MembershipId,
        bool AllModels,
        IReadOnlyList<LlmProvider> Providers,
        IReadOnlyList<LlmModelCategory> Categories,
        IReadOnlyList<string> ModelIds,
        decimal? MonthlyLimitUsd,
        DateOnly Month,
        decimal SpentUsd,
        IReadOnlyList<Model> Models);

    /// <summary>A model the tenant can use.</summary>
    /// <param name="Id">The catalog id of the model.</param>
    /// <param name="Provider">The provider that serves the model.</param>
    /// <param name="DisplayName">The product name of the model.</param>
    /// <param name="Category">What the model is for.</param>
    public sealed record Model(string Id, LlmProvider Provider, string DisplayName, LlmModelCategory Category);

    /// <summary>Reads the model access of a member.</summary>
    /// <param name="id">The membership.</param>
    /// <param name="sender">Sends the query.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The access; forbidden unless the caller is an owner or an administrator; not found; a conflict when the member is the owner or the caller.</returns>
    public static async Task<Results<Ok<Response>, ProblemHttpResult>> HandleAsync(
        Guid id, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetMemberLlmAccessQuery(id), cancellationToken);
        if (!result.IsSuccess)
        {
            return ErrorResults.Problem(result.Error, httpContext);
        }

        var access = result.Value;
        return TypedResults.Ok(new Response(
            access.MembershipId,
            access.AllModels,
            access.Providers,
            access.Categories,
            access.ModelIds,
            access.MonthlyLimitUsd,
            access.Month,
            access.SpentUsd,
            access.Models.Select(model => new Model(model.Id, model.Provider, model.DisplayName, model.Category)).ToList()));
    }
}
