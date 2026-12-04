using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using FluentValidation;

namespace Backend.Application.Llm;

/// <summary>The validation rules shared by the LLM settings use cases.</summary>
public static class LlmRules
{
    /// <summary>The shortest key accepted, once trimmed: longer than the part shown again, so most of it stays secret.</summary>
    public const int ApiKeyMinLength = TenantLlmKey.SuffixLength * 2;

    /// <summary>The longest key accepted, once trimmed.</summary>
    public const int ApiKeyMaxLength = 500;

    /// <summary>Requires one of the supported providers.</summary>
    /// <param name="rule">The rule of the provider property.</param>
    /// <typeparam name="T">The validated command.</typeparam>
    /// <returns>The rule, for chaining.</returns>
    public static IRuleBuilderOptions<T, LlmProvider> ValidLlmProvider<T>(this IRuleBuilder<T, LlmProvider> rule) =>
        rule.IsInEnum().WithErrorCode(LlmErrors.ProviderInvalidCode);

    /// <summary>Tells whether a role reads and changes the LLM settings of the tenant.</summary>
    /// <param name="role">The role of the caller in the tenant.</param>
    /// <returns>Whether the caller is an owner or an administrator.</returns>
    public static bool ManagesSettings(TenantRole role) => role is TenantRole.Owner or TenantRole.Admin;
}
