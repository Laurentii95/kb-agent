using System.Reflection;

namespace Backend.Agent.Evaluation;

/// <summary>The files the evaluation reads and writes: its settings, the private corpus and cases, the reports and baselines.</summary>
internal static class EvaluationPaths
{
    private const string ProjectDirectoryKey = "ProjectDirectory";

    private static readonly string Project = typeof(EvaluationPaths).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(attribute => attribute.Key == ProjectDirectoryKey)
        .Value ?? throw new InvalidOperationException("The assembly does not record its project folder.");

    /// <summary>The settings of the evaluation.</summary>
    public static string Settings { get; } = Path.Combine(Project, "appsettings.json");

    /// <summary>The folder of the corpus and the cases, kept private in the rules submodule, never in this repository.</summary>
    public static string Data { get; } =
        Path.GetFullPath(Path.Combine(Project, "..", "..", "..", ".claude", "project-rules", "kb-agent", "evaluation"));

    /// <summary>The folder of the source files of the corpus, one subfolder per file extension.</summary>
    public static string Corpus { get; } = Path.Combine(Data, "corpus");

    /// <summary>The file of the cases.</summary>
    public static string Cases { get; } = Path.Combine(Data, "cases.json");

    /// <summary>The folder the reports of every run are written to, outside version control.</summary>
    public static string Reports { get; } = Path.GetFullPath(Path.Combine(Project, "..", "..", "artifacts", "evaluation"));

    /// <summary>The folder of the accepted baselines, one per model, outside version control.</summary>
    public static string Baselines { get; } = Path.Combine(Reports, "baselines");

    /// <summary>The settings of the API, so the agent runs with the configuration it is deployed with.</summary>
    public static string ApiSettings { get; } = Path.GetFullPath(Path.Combine(Project, "..", "..", "src", "Backend.Api", "appsettings.json"));
}
