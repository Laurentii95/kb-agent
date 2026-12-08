using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using FluentValidation;

namespace Backend.Application.Llm.UpdateMemberLlmAccess;

/// <summary>Validates the providers, the categories, the model ids and the limit of the access of a member.</summary>
public sealed class UpdateMemberLlmAccessValidator : AbstractValidator<UpdateMemberLlmAccessCommand>
{
    public UpdateMemberLlmAccessValidator()
    {
        RuleFor(command => command.Providers).NotNull().WithErrorCode(LlmErrors.ProviderInvalidCode);
        RuleForEach(command => command.Providers).ValidLlmProvider();
        RuleFor(command => command.Categories).NotNull().WithErrorCode(LlmErrors.CategoryInvalidCode);
        RuleForEach(command => command.Categories).IsInEnum().WithErrorCode(LlmErrors.CategoryInvalidCode);
        RuleFor(command => command.ModelIds).NotNull().WithErrorCode(LlmErrors.ModelUnavailableCode);
        RuleForEach(command => command.ModelIds).Must(IsModelId).WithErrorCode(LlmErrors.ModelUnavailableCode);
        RuleFor(command => command.MonthlyLimitUsd)
            .Must(limit => limit is not { } amount || Tenant.IsUsageLimit(amount))
            .WithErrorCode(LlmErrors.UsageLimitInvalidCode);
    }

    private static bool IsModelId(string? modelId) => modelId is { Length: > 0 and <= Tenant.LlmModelIdMaxLength };
}
