using System.Globalization;

namespace Backend.Domain.Accounts;

/// <summary>Conversions of the languages a user can choose.</summary>
public static class LanguageExtensions
{
    /// <summary>Returns the culture name of a language, used to select its localized texts.</summary>
    /// <param name="language">The language.</param>
    /// <returns>The neutral culture name of the language.</returns>
    public static string CultureName(this Language language) => CultureNameOf(language);

    /// <summary>Returns the language of a culture.</summary>
    /// <param name="culture">The culture, neutral or specific.</param>
    /// <returns>The supported language of the culture, or English when its language is not supported.</returns>
    public static Language FromCulture(CultureInfo culture) =>
        Enum.GetValues<Language>().FirstOrDefault(
            language => CultureNameOf(language) == culture.TwoLetterISOLanguageName, Language.En);

    private static string CultureNameOf(Language language) => language switch
    {
        Language.En => "en",
        Language.It => "it",
        Language.De => "de",
        Language.Es => "es",
        _ => throw new ArgumentOutOfRangeException(nameof(language), language, "Unknown language."),
    };
}
