using AwesomeAssertions;
using Backend.Domain.Documents;
using Backend.Infrastructure.Ingestion;
using Xunit;

namespace Backend.Infrastructure.Tests.Ingestion;

public sealed class WhatlangLanguageDetectorTests : IDisposable
{
    private readonly WhatlangLanguageDetector _detector = new();

    public void Dispose() => _detector.Dispose();

    [Theory]
    [InlineData("Il contratto con il fornitore deve essere disdetto con almeno novanta giorni di preavviso tramite raccomandata.", DocumentLanguage.Italian)]
    [InlineData("Der Vertrag mit dem Lieferanten muss mit einer Frist von mindestens neunzig Tagen schriftlich gekündigt werden.", DocumentLanguage.German)]
    [InlineData("El contrato con el proveedor debe rescindirse con un preaviso de al menos noventa días mediante carta certificada.", DocumentLanguage.Spanish)]
    [InlineData("The contract with the supplier must be terminated with at least ninety days of notice by registered letter.", DocumentLanguage.English)]
    public void Detects_the_supported_languages(string text, DocumentLanguage language)
    {
        _detector.Detect(text).Should().Be(language);
    }

    [Fact]
    public void Returns_other_for_a_language_that_is_not_supported()
    {
        _detector.Detect("Le contrat avec le fournisseur doit être résilié avec un préavis d'au moins quatre-vingt-dix jours par lettre recommandée.")
            .Should().Be(DocumentLanguage.Other);
    }

    [Fact]
    public void Returns_other_when_the_language_cannot_be_detected_with_confidence()
    {
        _detector.Detect("12 345 / 67-89").Should().Be(DocumentLanguage.Other);
    }
}
