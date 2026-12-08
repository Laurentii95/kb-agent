namespace Backend.Application.Llm;

/// <summary>A cost counted in advance in the usage of the active tenant, until the real cost is known.</summary>
/// <param name="Month">The first day of the month the cost is counted in.</param>
/// <param name="CostUsd">The cost reserved, in US dollars.</param>
public sealed record TenantUsageReservation(DateOnly Month, decimal CostUsd);
