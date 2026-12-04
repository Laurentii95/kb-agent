using Backend.Domain.Llm;
using FluentValidation;

namespace Backend.Application.Llm.SetLlmProviderKey;

/// <summary>Validates the provider and the length of a new key.</summary>
public sealed class SetLlmProviderKeyValidator : AbstractValidator<SetLlmProviderKeyCommand>
{
    public SetLlmProviderKeyValidator()
    {
        RuleFor(command => command.Provider).ValidLlmProvider();
        RuleFor(command => command.ApiKey)
            .Must(apiKey => apiKey?.Trim() is { Length: >= LlmRules.ApiKeyMinLength and <= LlmRules.ApiKeyMaxLength })
            .WithErrorCode(LlmErrors.ApiKeyInvalidCode);
    }
}
