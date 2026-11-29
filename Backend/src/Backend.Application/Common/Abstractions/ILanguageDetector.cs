using Backend.Domain.Documents;

namespace Backend.Application.Common.Abstractions;

/// <summary>Detects the language of the text of documents.</summary>
public interface ILanguageDetector
{
    /// <summary>Detects the main language of a text.</summary>
    /// <param name="text">The text of a document.</param>
    /// <returns>The language, or <see cref="DocumentLanguage.Other"/> when it is not supported or not detected with confidence.</returns>
    public DocumentLanguage Detect(string text);
}
