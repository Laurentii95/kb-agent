namespace Backend.Domain.Documents;

/// <summary>Recognizes the format of an uploaded file from its name and checks that its content matches it.</summary>
public static class DocumentFormats
{
    /// <summary>The number of leading bytes of a file that <see cref="MatchesContent"/> needs to check it.</summary>
    public const int ContentCheckLength = 8192;

    private const byte NullByte = 0;

    private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();

    private static readonly byte[] ZipSignature = [0x50, 0x4B, 0x03, 0x04];

    private static readonly Dictionary<string, DocumentFormat> FormatsByExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = DocumentFormat.Pdf,
        [".docx"] = DocumentFormat.Docx,
        [".txt"] = DocumentFormat.Text,
        [".md"] = DocumentFormat.Markdown,
    };

    /// <summary>Recognizes the format of a file from the extension of its name.</summary>
    /// <param name="fileName">The name of the file, leading and trailing white space ignored.</param>
    /// <returns>The format, or <see langword="null"/> when the extension is not supported.</returns>
    public static DocumentFormat? FromFileName(string fileName) =>
        FormatsByExtension.TryGetValue(Path.GetExtension(fileName.Trim()), out var format) ? format : null;

    /// <summary>The media type a file of the format is stored with.</summary>
    /// <param name="format">The format of the file.</param>
    /// <returns>The media type.</returns>
    public static string ContentTypeOf(DocumentFormat format) => format switch
    {
        DocumentFormat.Pdf => "application/pdf",
        DocumentFormat.Docx => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        DocumentFormat.Text => "text/plain",
        DocumentFormat.Markdown => "text/markdown",
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown document format."),
    };

    /// <summary>Tells whether the content of a file is of the format its name claims.</summary>
    /// <param name="format">The format recognized from the name of the file.</param>
    /// <param name="header">The leading bytes of the file, at most <see cref="ContentCheckLength"/>.</param>
    /// <returns>Whether the content matches the format.</returns>
    public static bool MatchesContent(DocumentFormat format, ReadOnlySpan<byte> header) => format switch
    {
        DocumentFormat.Pdf => header.StartsWith(PdfSignature),
        DocumentFormat.Docx => header.StartsWith(ZipSignature),
        DocumentFormat.Text or DocumentFormat.Markdown => !header.Contains(NullByte),
        _ => false,
    };
}
