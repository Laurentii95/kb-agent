using Backend.Domain.Tenants;
using FluentValidation;

namespace Backend.Application.Invitations;

/// <summary>The validation rules of the values of an invitation link.</summary>
public static class InvitationLinkRules
{
    /// <summary>Requires a value of the link; a missing one makes the whole link invalid.</summary>
    /// <param name="rule">The rule of the property holding the value.</param>
    /// <typeparam name="T">The validated request.</typeparam>
    /// <typeparam name="TProperty">The type of the value.</typeparam>
    /// <returns>The rule, for chaining.</returns>
    public static IRuleBuilderOptions<T, TProperty> ValidLinkValue<T, TProperty>(this IRuleBuilder<T, TProperty> rule) =>
        rule.NotEmpty().WithErrorCode(InvitationErrors.LinkInvalid.Code);
}
