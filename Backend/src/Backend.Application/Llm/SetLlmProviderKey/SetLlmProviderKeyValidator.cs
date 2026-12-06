using Backend.Domain.Llm;
using FluentValidation;

namespace Backend.Application.Llm.SetLlmProviderKey;

/// <summary>Validates the provider, the length of a new key and, where the provider requires it, the paid tier confirmation.</summary>
public sealed class SetLlmProviderKeyValidator : AbstractValidator<SetLlmProviderKeyCommand>
{
    public SetLlmProviderKeyValidator()
    {
        RuleFor(command => command.Provider).ValidLlmProvider();
        RuleFor(command => command.ApiKey)
            .Must(apiKey => apiKey?.Trim() is { Length: >= LlmRules.ApiKeyMinLength and <= LlmRules.ApiKeyMaxLength })
            .WithErrorCode(LlmErrors.ApiKeyInvalidCode);
        RuleFor(command => command.PaidTierConfirmed)
            .Equal(true)
            .When(command => LlmRules.RequiresPaidTier(command.Provider))
            .WithErrorCode(LlmErrors.PaidTierUnconfirmedCode);
    }
}
