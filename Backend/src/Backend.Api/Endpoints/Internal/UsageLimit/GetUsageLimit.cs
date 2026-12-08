using Backend.Api.Endpoints.Common;
using Backend.Application.Llm.GetUsageLimit;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Backend.Api.Endpoints.Internal.UsageLimit;

/// <summary>Returns the monthly usage limit of the active tenant, with what it spent in the current month.</summary>
public static class GetUsageLimit
{
    /// <summary>The monthly usage limit of the tenant.</summary>
    /// <param name="MonthlyLimitUsd">The estimated cost of the models the tenant may spend in a calendar month, in US dollars; none for no limit.</param>
    /// <param name="Month">The first day of the current month, in UTC.</param>
    /// <param name="SpentUsd">The estimated cost spent in the current month, in US dollars.</param>
    public sealed record Response(decimal? MonthlyLimitUsd, DateOnly Month, decimal SpentUsd);

    /// <summary>Reads the usage limit.</summary>
    /// <param name="sender">Sends the query.</param>
    /// <param name="httpContext">The current request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The usage limit; forbidden unless the caller is an owner or an administrator.</returns>
    public static async Task<Results<Ok<Response>, ProblemHttpResult>> HandleAsync(
        ISender sender, HttpContext httpContext, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetUsageLimitQuery(), cancellationToken);
        if (!result.IsSuccess)
        {
            return ErrorResults.Problem(result.Error, httpContext);
        }

        var usageLimit = result.Value;
        return TypedResults.Ok(new Response(usageLimit.MonthlyLimitUsd, usageLimit.Month, usageLimit.SpentUsd));
    }
}
