using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using FluentValidation;

namespace Backend.Application.Llm.UpdateLlmSettings;

/// <summary>Validates the model ids, and that the default model is one of the enabled models, required when any is enabled.</summary>
public sealed class UpdateLlmSettingsValidator : AbstractValidator<UpdateLlmSettingsCommand>
{
    public UpdateLlmSettingsValidator()
    {
        RuleFor(command => command.EnabledModelIds).NotNull().WithErrorCode(LlmErrors.ModelUnavailableCode);
        RuleForEach(command => command.EnabledModelIds)
            .Must(IsModelId)
            .WithErrorCode(LlmErrors.ModelUnavailableCode);
        RuleFor(command => command.DefaultModelId)
            .NotNull()
            .When(command => command.EnabledModelIds is { Count: > 0 })
            .WithErrorCode(LlmErrors.DefaultModelRequiredCode);
        RuleFor(command => command.DefaultModelId)
            .Must((command, modelId) => command.EnabledModelIds?.Contains(modelId) == true)
            .When(command => command.DefaultModelId is not null)
            .WithErrorCode(LlmErrors.DefaultModelNotEnabledCode);
    }

    private static bool IsModelId(string? modelId) => modelId is { Length: > 0 and <= Tenant.LlmModelIdMaxLength };
}
