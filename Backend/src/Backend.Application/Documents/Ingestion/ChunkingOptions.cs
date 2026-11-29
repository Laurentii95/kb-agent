using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Documents.Ingestion;

/// <summary>How the text of documents is split into the chunks that are embedded and searched.</summary>
public sealed class ChunkingOptions
{
    public const string SectionName = "Chunking";

    private const int DefaultMaxLength = 2000;

    private const int DefaultOverlap = 200;

    private const int MinMaxLength = 200;

    /// <summary>The largest number of characters in a chunk.</summary>
    [Range(MinMaxLength, int.MaxValue)]
    public int MaxLength { get; init; } = DefaultMaxLength;

    /// <summary>The number of characters at the end of a chunk repeated at the start of the next one; less than half of <see cref="MaxLength"/>.</summary>
    [Range(0, int.MaxValue)]
    public int Overlap { get; init; } = DefaultOverlap;
}
