using System.Text.Json;

namespace Backend.Agent.Evaluation;

/// <summary>Reads the cases of the evaluation and checks them against the corpus.</summary>
internal static class EvaluationCases
{
    /// <summary>Reads the cases.</summary>
    /// <param name="path">The file of the cases.</param>
    /// <param name="corpus">The documents of the corpus, which the expected sources must name.</param>
    /// <param name="cancellationToken">Cancels the reading.</param>
    /// <returns>The cases, in the order of the file.</returns>
    public static async Task<IReadOnlyList<EvaluationCase>> ReadAsync(
        string path, IReadOnlyList<CorpusDocument> corpus, CancellationToken cancellationToken)
    {
        await using var file = File.OpenRead(path);
        var cases = await JsonSerializer.DeserializeAsync<List<EvaluationCase>>(file, EvaluationJson.Options, cancellationToken)
            ?? throw new InvalidOperationException("The file of the cases is empty.");
        var duplicate = cases.GroupBy(@case => @case.Id).FirstOrDefault(group => group.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidOperationException($"The case id {duplicate.Key} is not unique.");
        }

        var names = corpus.Select(document => document.Name).ToHashSet(StringComparer.Ordinal);
        var unknown = cases.SelectMany(@case => @case.ExpectedSources).FirstOrDefault(source => !names.Contains(source));
        if (unknown is not null)
        {
            throw new InvalidOperationException($"The expected source {unknown} is not a document of the corpus.");
        }

        return cases;
    }

    /// <summary>Selects the cases to run.</summary>
    /// <param name="cases">Every case.</param>
    /// <param name="caseIds">The ids of the cases to run, separated by commas; every case when empty.</param>
    /// <returns>The selected cases, in the order of the file.</returns>
    public static IReadOnlyList<EvaluationCase> Select(IReadOnlyList<EvaluationCase> cases, string? caseIds)
    {
        if (string.IsNullOrWhiteSpace(caseIds))
        {
            return cases;
        }

        var ids = caseIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet(StringComparer.Ordinal);
        var unknown = ids.FirstOrDefault(id => cases.All(@case => @case.Id != id));
        if (unknown is not null)
        {
            throw new InvalidOperationException($"The case id {unknown} is not in the file of the cases.");
        }

        return cases.Where(@case => ids.Contains(@case.Id)).ToList();
    }
}
