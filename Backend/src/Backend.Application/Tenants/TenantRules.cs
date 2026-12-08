using Backend.Domain.Tenants;
using FluentValidation;

namespace Backend.Application.Tenants;

/// <summary>The rules shared by the use cases that name a tenant.</summary>
public static class TenantRules
{
    /// <summary>Tells whether a text is a valid tenant name.</summary>
    /// <param name="name">The name, as entered.</param>
    /// <returns>Whether the name is not blank and within the maximum length once trimmed.</returns>
    public static bool IsValidName(string? name) => HasValidName(name);

    /// <summary>Requires a tenant name that is not blank and within the maximum length once trimmed.</summary>
    /// <param name="rule">The rule of the name property.</param>
    /// <typeparam name="T">The validated command.</typeparam>
    /// <returns>The rule, for chaining.</returns>
    public static IRuleBuilderOptions<T, string> ValidTenantName<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(name => HasValidName(name)).WithErrorCode(TenantErrors.NameInvalidCode);

    private static bool HasValidName(string? name) =>
        !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= Tenant.NameMaxLength;
}
