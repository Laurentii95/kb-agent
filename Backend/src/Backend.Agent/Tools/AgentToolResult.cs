using System.Text.Json;

namespace Backend.Agent.Tools;

/// <summary>What a tool returns to the model, and the documents it returned content or metadata of.</summary>
/// <param name="Content">The result for the model, as JSON.</param>
/// <param name="Documents">The documents the result comes from, each once.</param>
public sealed record AgentToolResult(string Content, IReadOnlyList<RetrievedDocument> Documents)
{
    internal static AgentToolResult Of<TOutput>(TOutput output, IEnumerable<RetrievedDocument> documents) =>
        new(JsonSerializer.Serialize(output, AgentJson.Options), documents.DistinctBy(document => document.Id).ToList());

    internal static AgentToolResult Error(string message) =>
        new(JsonSerializer.Serialize(new ToolError(message), AgentJson.Options), []);

    private sealed record ToolError(string Error);
}
