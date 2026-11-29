using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Documents;

/// <summary>The limits of the files uploaded as documents.</summary>
public sealed class DocumentUploadOptions
{
    public const string SectionName = "DocumentUpload";

    private const long DefaultMaxSizeBytes = 50L * 1024 * 1024;

    /// <summary>The largest file accepted.</summary>
    [Range(1, long.MaxValue)]
    public long MaxSizeBytes { get; init; } = DefaultMaxSizeBytes;
}
