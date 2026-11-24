using System.ComponentModel.DataAnnotations;

namespace Backend.Infrastructure.Queue;

/// <summary>How the worker takes jobs from the queue and retries them.</summary>
public sealed class QueueOptions
{
    public const string SectionName = "Queue";

    private const int DefaultMaxAttempts = 5;

    /// <summary>The number of attempts after which a failing job is marked failed.</summary>
    [Range(1, 100)]
    public int MaxAttempts { get; init; } = DefaultMaxAttempts;

    /// <summary>The wait before the second attempt; it doubles at every further attempt.</summary>
    [Range(typeof(TimeSpan), "00:00:01", "01:00:00")]
    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>How long a leased job stays hidden from other consumers; longer than any job runs.</summary>
    [Range(typeof(TimeSpan), "00:00:10", "02:00:00")]
    public TimeSpan LeaseDuration { get; init; } = TimeSpan.FromMinutes(5);

    /// <summary>The wait before looking for due jobs again when the queue is empty.</summary>
    [Range(typeof(TimeSpan), "00:00:00.100", "00:01:00")]
    public TimeSpan PollingInterval { get; init; } = TimeSpan.FromSeconds(1);
}
