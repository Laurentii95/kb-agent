using Backend.Domain.Documents;
using FluentValidation;

namespace Backend.Application.Documents;

/// <summary>The validation rules shared by the document use cases, and the normalization of their names.</summary>
public static class DocumentRules
{
    /// <summary>Requires a name that is not blank and stays within the maximum length once trimmed.</summary>
    /// <param name="rule">The rule of the name property.</param>
    /// <typeparam name="T">The validated command.</typeparam>
    /// <returns>The rule, for chaining.</returns>
    public static IRuleBuilderOptions<T, string> ValidDocumentName<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(HasValidLength).WithErrorCode(DocumentErrors.NameInvalidCode);

    /// <summary>Tells whether a name is not blank and stays within the maximum length once trimmed.</summary>
    /// <param name="name">The name entered by the caller.</param>
    /// <returns>Whether the name is valid.</returns>
    public static bool IsValidName(string? name) => HasValidLength(name);

    /// <summary>Removes the leading and trailing white space of a name.</summary>
    /// <param name="name">The name entered by the caller.</param>
    /// <returns>The name as stored.</returns>
    public static string NormalizeName(string? name) => TrimName(name);

    private static bool HasValidLength(string? name) => TrimName(name) is { Length: > 0 and <= Document.NameMaxLength };

    private static string TrimName(string? name) => name?.Trim() ?? string.Empty;
}
