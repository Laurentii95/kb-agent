using Backend.Domain.Common;
using MediatR;

namespace Backend.Application.Llm.GetUsageLimit;

/// <summary>Reads the monthly usage limit of the active tenant and what it spent in the current month.</summary>
public sealed record GetUsageLimitQuery : IRequest<Result<UsageLimitDto>>;
