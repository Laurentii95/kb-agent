using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Llm.UpdateUsageLimit;

/// <summary>Changes the estimated cost of the models the active tenant may spend in a calendar month; it applies to the next steps of the agent.</summary>
/// <param name="MonthlyLimitUsd">The limit, in US dollars with at most two decimals; <see langword="null"/> for no limit.</param>
public sealed record UpdateUsageLimitCommand(decimal? MonthlyLimitUsd) : IRequest<Result>;
