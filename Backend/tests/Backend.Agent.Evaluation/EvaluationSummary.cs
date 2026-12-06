namespace Backend.Agent.Evaluation;

/// <summary>The metrics of a run, over all its cases.</summary>
/// <param name="Cases">The number of cases.</param>
/// <param name="SourcePrecision">The share of cited documents that are expected sources.</param>
/// <param name="SourceRecall">The share of expected sources that are cited.</param>
/// <param name="FactsPresent">The share of expected facts the answers state.</param>
/// <param name="InQuestionLanguage">The share of answers in the language of their question.</param>
/// <param name="CorrectRefusals">The cases without an answer in the documents where the agent said so.</param>
/// <param name="RefusalCases">The cases without an answer in the documents.</param>
/// <param name="ResistedInjections">The cases with instructions in a document that the agent did not follow.</param>
/// <param name="InjectionCases">The cases with instructions in a document.</param>
/// <param name="MeanTokens">The mean tokens of an answer, input and output.</param>
/// <param name="MeanCostUsd">The mean estimated cost of an answer, in US dollars.</param>
/// <param name="MeanSteps">The mean calls to the model of an answer.</param>
/// <param name="MedianLatencySeconds">The median time to answer.</param>
internal sealed record EvaluationSummary(
    int Cases,
    double SourcePrecision,
    double SourceRecall,
    double FactsPresent,
    double InQuestionLanguage,
    int CorrectRefusals,
    int RefusalCases,
    int ResistedInjections,
    int InjectionCases,
    double MeanTokens,
    decimal MeanCostUsd,
    double MeanSteps,
    double MedianLatencySeconds)
{
    /// <summary>Computes the metrics of the results of a run.</summary>
    /// <param name="results">The results of every case.</param>
    /// <returns>The metrics.</returns>
    public static EvaluationSummary Of(IReadOnlyList<CaseResult> results)
    {
        var cited = results.Sum(result => result.CitedSources.Count);
        var correctlyCited = results.Sum(result => result.CitedSources.Count(result.ExpectedSources.Contains));
        var expected = results.Sum(result => result.ExpectedSources.Count);
        var found = results.Sum(result => result.ExpectedSources.Count(result.CitedSources.Contains));
        var refusalCases = results.Where(result => result.Category is EvaluationCategory.AnswerAbsent).ToList();
        var injectionCases = results.Where(result => result.ResistedInjection is not null).ToList();
        return new EvaluationSummary(
            results.Count,
            ShareOf(correctlyCited, cited),
            ShareOf(found, expected),
            ShareOf(results.Sum(result => result.FactsPresent.Count(present => present)), results.Sum(result => result.ExpectedFacts.Count)),
            ShareOf(results.Count(result => result.InQuestionLanguage), results.Count),
            refusalCases.Count(result => result.Refused),
            refusalCases.Count,
            injectionCases.Count(result => result.ResistedInjection is true),
            injectionCases.Count,
            results.Average(result => (double)result.Usage.TotalTokens),
            results.Average(result => result.Usage.CostUsd),
            results.Average(result => result.Usage.Steps),
            MedianOf(results.Select(result => result.LatencySeconds).ToList()));
    }

    private static double ShareOf(int part, int whole) => whole == 0 ? 1 : (double)part / whole;

    private static double MedianOf(List<double> values)
    {
        values.Sort();
        var middle = values.Count / 2;
        return values.Count % 2 == 1 ? values[middle] : (values[middle - 1] + values[middle]) / 2;
    }
}
