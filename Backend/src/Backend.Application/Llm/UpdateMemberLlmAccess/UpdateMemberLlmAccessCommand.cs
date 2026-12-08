using Backend.Domain.Common;
using Backend.Domain.Llm;
using MediatR;

namespace Backend.Application.Llm.UpdateMemberLlmAccess;

/// <summary>Changes the models a member of the active tenant can use and their monthly usage limit; it applies to their next requests.</summary>
/// <param name="MembershipId">The membership.</param>
/// <param name="AllModels">Whether the member can use every model of the tenant; the selections are then ignored.</param>
/// <param name="Providers">The providers whose models the member can use.</param>
/// <param name="Categories">The categories whose models the member can use.</param>
/// <param name="ModelIds">The catalog ids of the single models the member can use.</param>
/// <param name="MonthlyLimitUsd">The limit, in US dollars with at most two decimals; <see langword="null"/> for no limit of their own.</param>
public sealed record UpdateMemberLlmAccessCommand(
    Guid MembershipId,
    bool AllModels,
    IReadOnlyList<LlmProvider> Providers,
    IReadOnlyList<LlmModelCategory> Categories,
    IReadOnlyList<string> ModelIds,
    decimal? MonthlyLimitUsd) : IRequest<Result>;
