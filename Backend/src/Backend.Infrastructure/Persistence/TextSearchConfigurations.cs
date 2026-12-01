using Backend.Domain.Documents;

namespace Backend.Infrastructure.Persistence;

/// <summary>The Postgres text search configurations the words of documents are indexed and searched with.</summary>
internal static class TextSearchConfigurations
{
    /// <summary>The configuration of the documents in the given language.</summary>
    /// <param name="language">The language of the document.</param>
    /// <returns>The name of the Postgres text search configuration.</returns>
    public static string Of(DocumentLanguage language) => language switch
    {
        DocumentLanguage.Italian => "italian",
        DocumentLanguage.German => "german",
        DocumentLanguage.Spanish => "spanish",
        DocumentLanguage.English => "english",
        DocumentLanguage.Other => "simple",
        _ => throw new ArgumentOutOfRangeException(nameof(language), language, "Unknown document language."),
    };
}
