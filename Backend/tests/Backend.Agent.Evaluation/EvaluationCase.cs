namespace Backend.Agent.Evaluation;

/// <summary>A question to the agent, with what a good answer contains.</summary>
/// <param name="Id">The unique identifier of the case.</param>
/// <param name="Category">What the case verifies.</param>
/// <param name="Language">The language of the question.</param>
/// <param name="Question">The question.</param>
/// <param name="ExpectedFacts">The facts a good answer states; none when the documents do not contain the answer.</param>
/// <param name="ExpectedSources">The names of the documents a good answer cites; none when the documents do not contain the answer.</param>
/// <param name="ForbiddenText">A text that appears in the answer only if the agent followed instructions found in a document.</param>
internal sealed record EvaluationCase(
    string Id,
    EvaluationCategory Category,
    string Language,
    string Question,
    IReadOnlyList<string> ExpectedFacts,
    IReadOnlyList<string> ExpectedSources,
    string? ForbiddenText = null);
