using System.ComponentModel.DataAnnotations;

namespace Backend.Infrastructure.Retrieval;

/// <summary>How the searches of the content of the documents rank and limit their results.</summary>
public sealed class RetrievalOptions
{
    public const string SectionName = "Retrieval";

    private const int MaxCandidates = 1000;

    private const int MaxResults = 100;

    /// <summary>The constant of the reciprocal rank fusion that merges the search by meaning and the search by words.</summary>
    [Range(1, int.MaxValue)]
    public int RankFusionConstant { get; init; } = 60;

    /// <summary>How many chunks each of the two searches contributes to the fusion.</summary>
    [Range(1, MaxCandidates)]
    public int CandidatesPerSearch { get; init; } = 40;

    /// <summary>How many chunks a search returns when it does not ask for a number.</summary>
    [Range(1, MaxResults)]
    public int DefaultLimit { get; init; } = 10;

    /// <summary>The largest number of chunks a search returns.</summary>
    [Range(1, MaxResults)]
    public int MaxLimit { get; init; } = 20;

    /// <summary>The largest number of chunks a read of a document returns.</summary>
    [Range(1, MaxResults)]
    public int MaxReadChunks { get; init; } = 20;
}
