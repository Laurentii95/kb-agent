namespace Backend.Agent.Evaluation;

/// <summary>How much worse than the baseline a metric may be before the report flags it as a regression.</summary>
internal static class EvaluationThresholds
{
    /// <summary>The largest drop of source precision, in share points.</summary>
    public const double SourcePrecisionDrop = 0.10;

    /// <summary>The largest drop of source recall, in share points.</summary>
    public const double SourceRecallDrop = 0.05;

    /// <summary>The largest drop of the expected facts present, in share points.</summary>
    public const double FactsPresentDrop = 0.05;

    /// <summary>The largest drop of the answers in the language of the question, in share points.</summary>
    public const double InQuestionLanguageDrop = 0.05;

    /// <summary>The largest relative increase of the mean tokens of an answer.</summary>
    public const double MeanTokensIncrease = 0.20;

    /// <summary>The largest relative increase of the mean calls to the model of an answer.</summary>
    public const double MeanStepsIncrease = 0.20;

    /// <summary>The largest relative increase of the median time to answer.</summary>
    public const double MedianLatencyIncrease = 0.30;
}
