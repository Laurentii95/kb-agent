using Backend.Api.Endpoints.Common;
using Backend.Application.Llm.UpdateUsageLimit;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.UsageLimit;

/// <summary>Changes the monthly usage limit of the active tenant; it applies to the next requests to the agent.</summary>
public static class UpdateUsageLimit
{
    /// <summary>The monthly usage limit of the tenant.</summary>
    /// <param name="MonthlyLimitUsd">The estimated cost of the models the tenant may spend in a calendar month, in US dollars with at most two decimals; none for no limit.</param>
    public sealed record Request(decimal? MonthlyLimitUsd);

    /// <summary>Saves the usage limit.</summary>
    /// <param name="request">The new limit.</param>
    /// <param name="sender">Sends the command.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>No content; the invalid fields; forbidden unless the caller is an owner or an administrator.</returns>
    public static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        Request request, ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new UpdateUsageLimitCommand(request.MonthlyLimitUsd), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : ErrorResults.Problem(result.Error, httpContext);
    }
}
