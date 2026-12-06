using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace Backend.Agent.Evaluation;

/// <summary>Writes plain paragraphs as a Word file.</summary>
internal static class WordFile
{
    /// <summary>Writes a Word file.</summary>
    /// <param name="paragraphs">The paragraphs of the file, in reading order.</param>
    /// <returns>The content of the file.</returns>
    public static byte[] Write(IReadOnlyList<string> paragraphs)
    {
        using var content = new MemoryStream();
        using (var word = WordprocessingDocument.Create(content, WordprocessingDocumentType.Document))
        {
            var main = word.AddMainDocumentPart();
            main.Document = new Document(new Body(paragraphs.Select(text => new Paragraph(new Run(new Text(text))))));
        }

        return content.ToArray();
    }
}
