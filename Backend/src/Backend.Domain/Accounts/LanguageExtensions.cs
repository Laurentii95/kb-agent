namespace Backend.Domain.Accounts;

/// <summary>Conversions of the languages a user can choose.</summary>
public static class LanguageExtensions
{
    /// <summary>Returns the culture name of a language, used to select its localized texts.</summary>
    /// <param name="language">The language.</param>
    /// <returns>The neutral culture name of the language.</returns>
    public static string CultureName(this Language language) => language switch
    {
        Language.En => "en",
        Language.It => "it",
        Language.De => "de",
        Language.Es => "es",
        _ => throw new ArgumentOutOfRangeException(nameof(language), language, "Unknown language."),
    };
}
