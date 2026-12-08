using Backend.Api.Endpoints.Common;
using Backend.Application.Llm.UpdateMemberLlmAccess;
using Backend.Domain.Llm;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.MemberLlmAccess;

/// <summary>Changes the models a member of the active tenant can use and their monthly usage limit; it applies to their next requests.</summary>
public static class UpdateMemberLlmAccess
{
    /// <summary>The model access of the member.</summary>
    /// <param name="AllModels">Whether the member can use every model of the tenant; the selections are then ignored.</param>
    /// <param name="Providers">The providers whose models the member can use.</param>
    /// <param name="Categories">The categories whose models the member can use.</param>
    /// <param name="ModelIds">The catalog ids of the single models the member can use.</param>
    /// <param name="MonthlyLimitUsd">The estimated cost of the models the member may spend in a calendar month, in US dollars with at most two decimals; none for no limit of their own.</param>
    public sealed record Request(
        bool AllModels,
        IReadOnlyList<LlmProvider> Providers,
        IReadOnlyList<LlmModelCategory> Categories,
        IReadOnlyList<string> ModelIds,
        decimal? MonthlyLimitUsd);

    /// <summary>Saves the model access of a member.</summary>
    /// <param name="id">The membership.</param>
    /// <param name="request">The new access.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>No content; the invalid fields; forbidden unless the caller is an owner or an administrator; not found; a conflict when the member is the owner or the caller.</returns>
    public static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        Guid id, Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var command = new UpdateMemberLlmAccessCommand(
            id, request.AllModels, request.Providers, request.Categories, request.ModelIds, request.MonthlyLimitUsd);
        var result = await sender.Send(command, cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : ErrorResults.Problem(result.Error, httpContext);
    }
}
