using FluentValidation;

namespace Backend.Application.Tenants.CreateTenant;

/// <summary>Validates the name of a new tenant.</summary>
public sealed class CreateTenantValidator : AbstractValidator<CreateTenantCommand>
{
    public CreateTenantValidator()
    {
        RuleFor(command => command.Name).ValidTenantName();
    }
}
