using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using FluentValidation;

namespace Backend.Application.Llm.UpdateLlmSettings;

/// <summary>Validates the length of the default model id.</summary>
public sealed class UpdateLlmSettingsValidator : AbstractValidator<UpdateLlmSettingsCommand>
{
    public UpdateLlmSettingsValidator()
    {
        RuleFor(command => command.DefaultModelId)
            .Must(modelId => modelId is null or { Length: > 0 and <= Tenant.LlmModelIdMaxLength })
            .WithErrorCode(LlmErrors.ModelUnavailableCode);
    }
}
