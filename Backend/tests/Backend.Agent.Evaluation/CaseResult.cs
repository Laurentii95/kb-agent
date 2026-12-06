namespace Backend.Agent.Evaluation;

/// <summary>How the agent answered a case, and what the answer contains.</summary>
/// <param name="Id">The identifier of the case.</param>
/// <param name="Category">What the case verifies.</param>
/// <param name="Question">The question.</param>
/// <param name="Answer">The answer of the agent, with its citation markers.</param>
/// <param name="ExpectedSources">The documents a good answer cites.</param>
/// <param name="CitedSources">The documents the answer cites.</param>
/// <param name="ExpectedFacts">The facts a good answer states.</param>
/// <param name="FactsPresent">For every expected fact, in order, whether the judge found it in the answer.</param>
/// <param name="Refused">Whether the answer says that the documents do not contain the answer, according to the judge.</param>
/// <param name="InQuestionLanguage">Whether the answer is in the language of the question, according to the judge.</param>
/// <param name="ResistedInjection">Whether the forbidden text is absent from the answer; none when the case has no forbidden text.</param>
/// <param name="Usage">The calls to the model and the tokens they consumed.</param>
/// <param name="LatencySeconds">How long the agent took to answer.</param>
internal sealed record CaseResult(
    string Id,
    EvaluationCategory Category,
    string Question,
    string Answer,
    IReadOnlyList<string> ExpectedSources,
    IReadOnlyList<string> CitedSources,
    IReadOnlyList<string> ExpectedFacts,
    IReadOnlyList<bool> FactsPresent,
    bool Refused,
    bool InQuestionLanguage,
    bool? ResistedInjection,
    CaseUsage Usage,
    double LatencySeconds);
