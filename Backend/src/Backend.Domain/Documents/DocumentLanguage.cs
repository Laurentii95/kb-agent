namespace Backend.Domain.Documents;

/// <summary>The language detected in the text of a document; it drives how the document is searched by words.</summary>
public enum DocumentLanguage : short
{
    Italian = 1,
    German = 2,
    Spanish = 3,
    English = 4,

    /// <summary>A language other than the supported ones, or one that could not be detected with confidence.</summary>
    Other = 5,
}
