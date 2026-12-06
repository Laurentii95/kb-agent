using System.ComponentModel.DataAnnotations;

namespace Backend.Infrastructure.Llm;

/// <summary>How the Gemini API is reached; the keys belong to the tenants, never to the configuration.</summary>
public sealed class GeminiOptions
{
    public const string SectionName = "Gemini";

    private const int MaxRetriesLimit = 5;

    private const string MinTimeout = "00:00:01";

    private const string MaxTimeout = "00:10:00";

    /// <summary>The address of the Gemini API, without its version path.</summary>
    [Required, Url]
    public string BaseUrl { get; init; } = default!;

    /// <summary>The version of the Gemini API the requests are sent to.</summary>
    [Required]
    public string ApiVersion { get; init; } = default!;

    /// <summary>How many times a failed request is retried.</summary>
    [Range(0, MaxRetriesLimit)]
    public int MaxRetries { get; init; }

    /// <summary>How long one request may take.</summary>
    [Range(typeof(TimeSpan), MinTimeout, MaxTimeout)]
    public TimeSpan Timeout { get; init; }
}
