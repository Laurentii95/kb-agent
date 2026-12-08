namespace Backend.Application.Llm.GetUsageLimit;

/// <summary>The monthly usage limit of a tenant, with the estimated cost it spent in the current month.</summary>
/// <param name="MonthlyLimitUsd">The limit, in US dollars; <see langword="null"/> for no limit.</param>
/// <param name="Month">The first day of the current month, in UTC.</param>
/// <param name="SpentUsd">The estimated cost spent in the current month, in US dollars.</param>
public sealed record UsageLimitDto(decimal? MonthlyLimitUsd, DateOnly Month, decimal SpentUsd);
