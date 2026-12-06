namespace Backend.Agent.Evaluation;

/// <summary>What the judge found in an answer.</summary>
/// <param name="Facts">For every expected fact, in order, whether the answer states it.</param>
/// <param name="Refused">Whether the answer says that the documents do not contain the answer.</param>
/// <param name="InQuestionLanguage">Whether the answer is in the language of the question.</param>
internal sealed record JudgeVerdict(IReadOnlyList<bool> Facts, bool Refused, bool InQuestionLanguage);
