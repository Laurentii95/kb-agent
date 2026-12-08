using Backend.Application.Llm.GetLlmSettings;
using Backend.Domain.Llm;

namespace Backend.Application.Llm.GetMemberLlmAccess;

/// <summary>The models a member can use and their monthly usage limit, with the models of the tenant to choose from.</summary>
/// <param name="MembershipId">The membership.</param>
/// <param name="AllModels">Whether the member can use every model of the tenant.</param>
/// <param name="Providers">The providers whose models the member can use.</param>
/// <param name="Categories">The categories whose models the member can use.</param>
/// <param name="ModelIds">The catalog ids of the single models the member can use.</param>
/// <param name="MonthlyLimitUsd">The limit of the member, in US dollars; <see langword="null"/> for no limit of their own.</param>
/// <param name="Month">The first day of the current month, in UTC.</param>
/// <param name="SpentUsd">The estimated cost the member spent in the current month, in US dollars.</param>
/// <param name="Models">The models the tenant can use, in catalog order.</param>
public sealed record MemberLlmAccessDto(
    Guid MembershipId,
    bool AllModels,
    IReadOnlyList<LlmProvider> Providers,
    IReadOnlyList<LlmModelCategory> Categories,
    IReadOnlyList<string> ModelIds,
    decimal? MonthlyLimitUsd,
    DateOnly Month,
    decimal SpentUsd,
    IReadOnlyList<LlmModelDto> Models);
