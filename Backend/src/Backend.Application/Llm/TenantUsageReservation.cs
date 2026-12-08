namespace Backend.Application.Llm;

/// <summary>A cost counted in advance in the usage of the active tenant and of a member, until the real cost is known.</summary>
/// <param name="Month">The first day of the month the cost is counted in.</param>
/// <param name="CostUsd">The cost reserved, in US dollars.</param>
/// <param name="MembershipId">The membership of the member the cost is also counted for; none for a user who is not a member.</param>
public sealed record TenantUsageReservation(DateOnly Month, decimal CostUsd, Guid? MembershipId);
