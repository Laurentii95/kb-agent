using System.Text;
using AwesomeAssertions;
using Backend.Application.Documents.Ingestion;
using Backend.Infrastructure.Ingestion;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using PdfPageSize = UglyToad.PdfPig.Content.PageSize;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;
using Xunit;
using WordDocument = DocumentFormat.OpenXml.Wordprocessing.Document;

namespace Backend.Infrastructure.Tests.Ingestion;

public sealed class TextExtractorTests
{
    private readonly TextExtractor _extractor = new();

    [Fact]
    public async Task Extracts_the_text_of_each_page_of_a_pdf_with_its_page_number()
    {
        var pdf = Pdf(["First page text"], ["Second page text"]);

        var blocks = await ExtractAsync(Domain.Documents.DocumentFormat.Pdf, pdf);

        blocks.Should().BeEquivalentTo(
            new[] { new TextBlock("First page text", 1), new TextBlock("Second page text", 2) },
            options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task Returns_no_blocks_for_a_pdf_without_text()
    {
        var blocks = await ExtractAsync(Domain.Documents.DocumentFormat.Pdf, Pdf([]));

        blocks.Should().BeEmpty();
    }

    [Fact]
    public async Task Returns_null_for_a_damaged_pdf()
    {
        var blocks = await ExtractAsync(Domain.Documents.DocumentFormat.Pdf, Encoding.ASCII.GetBytes("%PDF-1.7\nnot a pdf"));

        blocks.Should().BeNull();
    }

    [Fact]
    public async Task Extracts_the_paragraphs_of_a_word_document_without_empty_ones()
    {
        var docx = Docx("Title", "", "First paragraph.", "Second paragraph.");

        var blocks = await ExtractAsync(Domain.Documents.DocumentFormat.Docx, docx);

        blocks.Should().BeEquivalentTo(
            new[] { new TextBlock("Title", null), new TextBlock("First paragraph.", null), new TextBlock("Second paragraph.", null) },
            options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task Returns_null_for_a_damaged_word_document()
    {
        var blocks = await ExtractAsync(Domain.Documents.DocumentFormat.Docx, [0x50, 0x4B, 0x03, 0x04, 0x00, 0x01]);

        blocks.Should().BeNull();
    }

    [Theory]
    [InlineData(Domain.Documents.DocumentFormat.Text)]
    [InlineData(Domain.Documents.DocumentFormat.Markdown)]
    public async Task Splits_plain_text_into_paragraphs_at_blank_lines(Domain.Documents.DocumentFormat format)
    {
        var text = "# Notes\r\n\r\nFirst line\r\nsame paragraph\r\n \r\n\r\nSecond paragraph\n";

        var blocks = await ExtractAsync(format, Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(text)).ToArray());

        blocks.Should().BeEquivalentTo(
            new[] { new TextBlock("# Notes", null), new TextBlock("First line\nsame paragraph", null), new TextBlock("Second paragraph", null) },
            options => options.WithStrictOrdering());
    }

    private async Task<IReadOnlyList<TextBlock>?> ExtractAsync(Domain.Documents.DocumentFormat format, byte[] content)
    {
        await using var stream = new MemoryStream(content);
        return await _extractor.ExtractAsync(format, stream, TestContext.Current.CancellationToken);
    }

    private static byte[] Pdf(params string[][] pages)
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        if (pages.Length == 0)
        {
            builder.AddPage(PdfPageSize.A4);
        }

        foreach (var lines in pages)
        {
            var page = builder.AddPage(PdfPageSize.A4);
            for (var index = 0; index < lines.Length; index++)
            {
                page.AddText(lines[index], 12, new PdfPoint(50, 750 - (index * 20)), font);
            }
        }

        return builder.Build();
    }

    private static byte[] Docx(params string[] paragraphs)
    {
        using var stream = new MemoryStream();
        using (var word = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            word.AddMainDocumentPart().Document = new WordDocument(
                new Body(paragraphs.Select(text => new Paragraph(new Run(new Text(text))))));
        }

        return stream.ToArray();
    }
}
