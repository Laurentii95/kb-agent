using Backend.Application.Documents.Ingestion;
using Backend.Domain.Documents;

namespace Backend.Application.Common.Abstractions;

/// <summary>Extracts the text of document files.</summary>
public interface ITextExtractor
{
    /// <summary>Extracts the text of a file, block by block in reading order.</summary>
    /// <param name="format">The format of the file.</param>
    /// <param name="content">The content of the file, read to its end.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The blocks of text, without empty ones; <see langword="null"/> when the file is damaged, encrypted or not readable in its format.</returns>
    public Task<IReadOnlyList<TextBlock>?> ExtractAsync(DocumentFormat format, Stream content, CancellationToken cancellationToken);
}
