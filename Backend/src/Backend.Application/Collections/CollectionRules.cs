using Backend.Domain.Collections;
using FluentValidation;

namespace Backend.Application.Collections;

/// <summary>The validation rules shared by the collection use cases, and the normalization of their texts.</summary>
public static class CollectionRules
{
    /// <summary>Requires a name that is not blank and stays within the maximum length once trimmed.</summary>
    /// <param name="rule">The rule of the name property.</param>
    /// <typeparam name="T">The validated command.</typeparam>
    /// <returns>The rule, for chaining.</returns>
    public static IRuleBuilderOptions<T, string> ValidCollectionName<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(name => TrimName(name) is { Length: > 0 and <= Collection.NameMaxLength })
            .WithErrorCode(CollectionErrors.NameInvalidCode);

    /// <summary>Requires a description, when given, within the maximum length once trimmed.</summary>
    /// <param name="rule">The rule of the description property.</param>
    /// <typeparam name="T">The validated command.</typeparam>
    /// <returns>The rule, for chaining.</returns>
    public static IRuleBuilderOptions<T, string?> ValidCollectionDescription<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(description => TrimDescription(description) is not { Length: > Collection.DescriptionMaxLength })
            .WithErrorCode(CollectionErrors.DescriptionInvalidCode);

    /// <summary>Removes the leading and trailing white space of a name.</summary>
    /// <param name="name">The name entered by the caller.</param>
    /// <returns>The name as stored.</returns>
    public static string NormalizeName(string? name) => TrimName(name);

    /// <summary>Removes the leading and trailing white space of a description; a blank one is no description.</summary>
    /// <param name="description">The description entered by the caller.</param>
    /// <returns>The description as stored, or <see langword="null"/>.</returns>
    public static string? NormalizeDescription(string? description) => TrimDescription(description);

    private static string TrimName(string? name) => name?.Trim() ?? string.Empty;

    private static string? TrimDescription(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : description.Trim();
}
