using Backend.Application.Common.Abstractions;
using Backend.Domain.Documents;
using Panlingo.LanguageIdentification.Whatlang;

namespace Backend.Infrastructure.Ingestion;

/// <summary>Detects the language of texts with Whatlang, on a sample of their beginning.</summary>
public sealed class WhatlangLanguageDetector : ILanguageDetector, IDisposable
{
    private const int SampleLength = 10_000;

    private readonly WhatlangDetector _detector = new();

    public DocumentLanguage Detect(string text)
    {
        var prediction = _detector.PredictLanguage(text.Length > SampleLength ? text[..SampleLength] : text);
        if (prediction is not { IsReliable: true })
        {
            return DocumentLanguage.Other;
        }

        return prediction.Language switch
        {
            WhatlangLanguage.Ita => DocumentLanguage.Italian,
            WhatlangLanguage.Deu => DocumentLanguage.German,
            WhatlangLanguage.Spa => DocumentLanguage.Spanish,
            WhatlangLanguage.Eng => DocumentLanguage.English,
            _ => DocumentLanguage.Other,
        };
    }

    public void Dispose() => _detector.Dispose();
}
