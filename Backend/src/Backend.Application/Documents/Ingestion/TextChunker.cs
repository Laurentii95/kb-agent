using System.Text;
using Microsoft.Extensions.Options;

namespace Backend.Application.Documents.Ingestion;

/// <summary>Splits the text of documents into chunks of bounded length, keeping paragraphs together where they fit.</summary>
public sealed class TextChunker
{
    private const string BlockSeparator = "\n\n";

    private static readonly string[] SentenceEnds = [". ", "! ", "? ", "\n"];

    private readonly ChunkingOptions _options;

    public TextChunker(IOptions<ChunkingOptions> options)
    {
        _options = options.Value;
    }

    /// <summary>Splits the blocks of text of a document into chunks.</summary>
    /// <param name="blocks">The blocks of text, in reading order.</param>
    /// <returns>The chunks, in reading order, each within the maximum length, with the overlap of the previous one at its start.</returns>
    public IReadOnlyList<TextChunk> Split(IReadOnlyList<TextBlock> blocks)
    {
        List<TextChunk> chunks = [];
        var current = new StringBuilder();
        int? page = null;
        foreach (var piece in blocks.SelectMany(SplitLongBlock))
        {
            if (current.Length > 0 && current.Length + BlockSeparator.Length + piece.Text.Length > _options.MaxLength)
            {
                var content = current.ToString();
                chunks.Add(new TextChunk(chunks.Count, content, page));
                current.Clear().Append(OverlapOf(content));
                page = piece.Page;
            }

            if (current.Length > 0)
            {
                current.Append(BlockSeparator);
            }

            page ??= piece.Page;
            current.Append(piece.Text);
        }

        if (current.Length > 0)
        {
            chunks.Add(new TextChunk(chunks.Count, current.ToString(), page));
        }

        return chunks;
    }

    private IEnumerable<TextBlock> SplitLongBlock(TextBlock block)
    {
        var limit = _options.MaxLength - _options.Overlap - BlockSeparator.Length;
        var text = block.Text;
        while (text.Length > limit)
        {
            var end = SplitPosition(text, limit);
            yield return block with { Text = text[..end].TrimEnd() };
            text = text[end..].TrimStart();
        }

        if (text.Length > 0)
        {
            yield return block with { Text = text };
        }
    }

    private static int SplitPosition(string text, int limit)
    {
        var window = text[..limit];
        var sentenceEnd = SentenceEnds.Max(end => window.LastIndexOf(end, StringComparison.Ordinal) + end.Length);
        if (sentenceEnd > limit / 2)
        {
            return sentenceEnd;
        }

        var space = window.LastIndexOf(' ');
        return space > 0 ? space + 1 : limit;
    }

    private string OverlapOf(string content)
    {
        if (_options.Overlap == 0)
        {
            return string.Empty;
        }

        if (content.Length <= _options.Overlap)
        {
            return content;
        }

        var tail = content[^_options.Overlap..];
        var wordStart = tail.IndexOf(' ');
        return (wordStart >= 0 ? tail[(wordStart + 1)..] : tail).Trim();
    }
}
