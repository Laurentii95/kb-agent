using System.Text;
using System.Text.RegularExpressions;
using Backend.Domain.Documents;

namespace Backend.Agent.Evaluation;

/// <summary>Reads the corpus from its text sources, one folder per file extension, and writes the PDF and Word files from them.</summary>
internal static partial class CorpusFiles
{
    /// <summary>Reads every document of the corpus.</summary>
    /// <param name="directory">The folder of the corpus.</param>
    /// <param name="cancellationToken">Cancels the reading.</param>
    /// <returns>The documents, ordered by folder and name.</returns>
    public static async Task<IReadOnlyList<CorpusDocument>> ReadAsync(string directory, CancellationToken cancellationToken)
    {
        List<CorpusDocument> documents = [];
        foreach (var folder in Directory.EnumerateDirectories(directory).Order(StringComparer.Ordinal))
        {
            var extension = Path.GetFileName(folder);
            foreach (var source in Directory.EnumerateFiles(folder).Order(StringComparer.Ordinal))
            {
                var name = $"{Path.GetFileNameWithoutExtension(source)}.{extension}";
                var format = DocumentFormats.FromFileName(name)
                    ?? throw new InvalidOperationException($"The corpus folder {extension} is not a supported document format.");
                var text = await File.ReadAllTextAsync(source, cancellationToken);
                documents.Add(new CorpusDocument(name, format, ContentOf(format, text)));
            }
        }

        return documents;
    }

    private static byte[] ContentOf(Domain.Documents.DocumentFormat format, string text) => format switch
    {
        Domain.Documents.DocumentFormat.Pdf => PdfFile.Write(ParagraphsOf(text)),
        Domain.Documents.DocumentFormat.Docx => WordFile.Write(ParagraphsOf(text)),
        _ => Encoding.UTF8.GetBytes(text),
    };

    private static List<string> ParagraphsOf(string text) =>
        BlankLines().Split(text.ReplaceLineEndings("\n"))
            .Select(paragraph => paragraph.ReplaceLineEndings(" ").Trim())
            .Where(paragraph => paragraph.Length > 0)
            .ToList();

    [GeneratedRegex(@"\n\s*\n")]
    private static partial Regex BlankLines();
}
