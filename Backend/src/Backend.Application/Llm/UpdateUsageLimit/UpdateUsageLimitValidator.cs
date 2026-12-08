using Backend.Domain.Llm;
using Backend.Domain.Tenants;
using FluentValidation;

namespace Backend.Application.Llm.UpdateUsageLimit;

/// <summary>Validates that the limit, when given, is an amount between zero and the largest limit, with at most two decimals.</summary>
public sealed class UpdateUsageLimitValidator : AbstractValidator<UpdateUsageLimitCommand>
{
    public UpdateUsageLimitValidator()
    {
        RuleFor(command => command.MonthlyLimitUsd)
            .Must(limit => limit is not { } amount || Tenant.IsUsageLimit(amount))
            .WithErrorCode(LlmErrors.UsageLimitInvalidCode);
    }
}
