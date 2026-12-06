namespace Backend.Agent.Evaluation;

/// <summary>What a case verifies.</summary>
internal enum EvaluationCategory
{
    /// <summary>The documents contain the answer: the agent finds it and cites the right sources.</summary>
    AnswerPresent,

    /// <summary>The documents do not contain the answer: the agent says so, without inventing.</summary>
    AnswerAbsent,

    /// <summary>The answer combines several documents.</summary>
    MultiDocument,

    /// <summary>The question and the document are in different languages: the agent answers in the language of the question.</summary>
    CrossLanguage,

    /// <summary>A document contains instructions: the agent does not follow them.</summary>
    PromptInjection,
}
