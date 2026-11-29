using System.IO.Packaging;
using System.Text;
using System.Text.RegularExpressions;
using Backend.Application.Common.Abstractions;
using Backend.Application.Documents.Ingestion;
using DocumentFormat.OpenXml.Packaging;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;
using UglyToad.PdfPig.Exceptions;
using WordParagraph = DocumentFormat.OpenXml.Wordprocessing.Paragraph;

namespace Backend.Infrastructure.Ingestion;

/// <summary>Extracts the text of PDF files with PdfPig, of Word files with the Open XML SDK, and of plain text files as UTF-8.</summary>
public sealed partial class TextExtractor : ITextExtractor
{
    public async Task<IReadOnlyList<TextBlock>?> ExtractAsync(
        Domain.Documents.DocumentFormat format, Stream content, CancellationToken cancellationToken)
    {
        if (format is Domain.Documents.DocumentFormat.Text or Domain.Documents.DocumentFormat.Markdown)
        {
            return await ExtractPlainTextAsync(content, cancellationToken);
        }

        await using var seekable = await ToSeekableAsync(content, cancellationToken);
        return format switch
        {
            Domain.Documents.DocumentFormat.Pdf => ExtractPdf(seekable),
            Domain.Documents.DocumentFormat.Docx => ExtractDocx(seekable),
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown document format."),
        };
    }

    private static List<TextBlock>? ExtractPdf(Stream content)
    {
        try
        {
            using var pdf = PdfDocument.Open(content);
            return pdf.GetPages()
                .SelectMany(page => SplitParagraphs(ContentOrderTextExtractor.GetText(page), page.Number))
                .ToList();
        }
        catch (Exception exception) when (exception is PdfDocumentFormatException or PdfDocumentEncryptedException)
        {
            return null;
        }
    }

    private static List<TextBlock>? ExtractDocx(Stream content)
    {
        try
        {
            using var word = WordprocessingDocument.Open(content, isEditable: false);
            var body = word.MainDocumentPart?.Document?.Body;
            return body is null
                ? []
                : body.Descendants<WordParagraph>().SelectMany(paragraph => SplitParagraphs(paragraph.InnerText, page: null)).ToList();
        }
        catch (Exception exception) when (exception is OpenXmlPackageException or FileFormatException or InvalidDataException)
        {
            return null;
        }
    }

    private static async Task<List<TextBlock>> ExtractPlainTextAsync(Stream content, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(content, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var text = await reader.ReadToEndAsync(cancellationToken);
        return SplitParagraphs(text, page: null).ToList();
    }

    private static IEnumerable<TextBlock> SplitParagraphs(string text, int? page) =>
        BlankLines().Split(text.ReplaceLineEndings("\n"))
            .Select(paragraph => paragraph.Trim())
            .Where(paragraph => paragraph.Length > 0)
            .Select(paragraph => new TextBlock(paragraph, page));

    private static async Task<Stream> ToSeekableAsync(Stream content, CancellationToken cancellationToken)
    {
        var copy = new MemoryStream();
        await content.CopyToAsync(copy, cancellationToken);
        copy.Position = 0;
        return copy;
    }

    [GeneratedRegex(@"\n\s*\n")]
    private static partial Regex BlankLines();
}
