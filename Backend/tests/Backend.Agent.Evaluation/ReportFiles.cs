using System.Text.Json;

namespace Backend.Agent.Evaluation;

/// <summary>Reads and writes reports as JSON and Markdown files.</summary>
internal static class ReportFiles
{
    private const string JsonExtension = ".json";

    private const string MarkdownExtension = ".md";

    /// <summary>Reads the baseline of a model.</summary>
    /// <param name="modelId">The catalog id of the model.</param>
    /// <param name="cancellationToken">Cancels the reading.</param>
    /// <returns>The accepted report of the model; none when the model has no baseline yet.</returns>
    public static async Task<EvaluationReport?> ReadBaselineAsync(string modelId, CancellationToken cancellationToken)
    {
        var path = Path.Combine(EvaluationPaths.Baselines, modelId + JsonExtension);
        if (!File.Exists(path))
        {
            return null;
        }

        await using var file = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<EvaluationReport>(file, EvaluationJson.Options, cancellationToken);
    }

    /// <summary>Writes a report as a JSON file and a Markdown file with the same name.</summary>
    /// <param name="report">The report.</param>
    /// <param name="metrics">The metrics, compared with the baseline.</param>
    /// <param name="directory">The folder of the files, created when missing.</param>
    /// <param name="name">The name of the files, without extension.</param>
    /// <param name="cancellationToken">Cancels the writing.</param>
    /// <returns>The path of the Markdown file.</returns>
    public static async Task<string> WriteAsync(
        EvaluationReport report, IReadOnlyList<MetricRow> metrics, string directory, string name, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(directory);
        await using (var json = File.Create(Path.Combine(directory, name + JsonExtension)))
        {
            await JsonSerializer.SerializeAsync(json, report, EvaluationJson.Options, cancellationToken);
        }

        var markdown = Path.Combine(directory, name + MarkdownExtension);
        await File.WriteAllTextAsync(markdown, ReportMarkdown.Write(report, metrics), cancellationToken);
        return markdown;
    }
}
