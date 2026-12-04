using FluentValidation;

namespace Backend.Application.Llm.RemoveLlmProviderKey;

/// <summary>Validates the provider of the key to remove.</summary>
public sealed class RemoveLlmProviderKeyValidator : AbstractValidator<RemoveLlmProviderKeyCommand>
{
    public RemoveLlmProviderKeyValidator()
    {
        RuleFor(command => command.Provider).ValidLlmProvider();
    }
}
