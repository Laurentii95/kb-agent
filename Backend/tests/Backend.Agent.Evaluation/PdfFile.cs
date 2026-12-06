using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace Backend.Agent.Evaluation;

/// <summary>Writes plain paragraphs as a PDF file, with a standard font.</summary>
internal static class PdfFile
{
    private const double FontSize = 10;

    private const double LineHeight = 14;

    private const double ParagraphSpacing = 10;

    private const double Margin = 50;

    private const double PageTop = 792;

    private const int MaxLineLength = 90;

    /// <summary>Writes a PDF file.</summary>
    /// <param name="paragraphs">The paragraphs of the file, in reading order.</param>
    /// <returns>The content of the file.</returns>
    public static byte[] Write(IReadOnlyList<string> paragraphs)
    {
        using var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        var page = builder.AddPage(PageSize.A4);
        var y = PageTop;
        foreach (var paragraph in paragraphs)
        {
            foreach (var line in LinesOf(paragraph))
            {
                if (y < Margin)
                {
                    page = builder.AddPage(PageSize.A4);
                    y = PageTop;
                }

                page.AddText(line, FontSize, new PdfPoint(Margin, y), font);
                y -= LineHeight;
            }

            y -= ParagraphSpacing;
        }

        return builder.Build();
    }

    private static List<string> LinesOf(string paragraph)
    {
        List<string> lines = [];
        var line = string.Empty;
        foreach (var word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.Length > 0 && line.Length + word.Length + 1 > MaxLineLength)
            {
                lines.Add(line);
                line = string.Empty;
            }

            line = line.Length == 0 ? word : $"{line} {word}";
        }

        lines.Add(line);
        return lines;
    }
}
