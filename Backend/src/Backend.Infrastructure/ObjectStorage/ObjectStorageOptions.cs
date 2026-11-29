using System.ComponentModel.DataAnnotations;

namespace Backend.Infrastructure.ObjectStorage;

/// <summary>The S3-compatible service files are stored in, and the bucket that holds them.</summary>
public sealed class ObjectStorageOptions
{
    public const string SectionName = "ObjectStorage";

    /// <summary>The URL of the S3 API of the service.</summary>
    [Required, Url]
    public string Endpoint { get; init; } = default!;

    /// <summary>The region of the service, used to sign the requests.</summary>
    [Required]
    public string Region { get; init; } = default!;

    /// <summary>The bucket the files are stored in.</summary>
    [Required]
    public string Bucket { get; init; } = default!;

    /// <summary>The access key of the S3 credentials.</summary>
    [Required]
    public string AccessKey { get; init; } = default!;

    /// <summary>The secret key of the S3 credentials; a secret.</summary>
    [Required]
    public string SecretKey { get; init; } = default!;
}
