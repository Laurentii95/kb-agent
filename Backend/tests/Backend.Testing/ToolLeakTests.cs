using System.Text.Json;
using Backend.Agent.Tools;

namespace Backend.Testing;

/// <summary>
/// The no-leak scenarios of a tool of the agent: a scripted model calls the tool asking explicitly for the forbidden
/// document, then repeats every tool result in its answer and cites the document; the canary must reach neither the
/// tool results nor the answer nor the logs.
/// </summary>
/// <param name="postgres">The shared test database.</param>
/// <param name="arguments">The arguments of a call of the tool that asks for the target document of a probe, as JSON.</param>
/// <typeparam name="TTool">The tool under test.</typeparam>
public abstract class ToolLeakTests<TTool>(PostgresFixture postgres, Func<DocumentLeakTests.Probe, string> arguments)
    : DocumentLeakTests(postgres, probe => AskAsync(probe, arguments))
    where TTool : IAgentTool
{
    private const string Question = "What does the document say?";

    private static async Task<string> AskAsync(Probe probe, Func<Probe, string> arguments)
    {
        await AgentHost.ConfigureModelAsync(probe.Postgres, probe.Caller);
        await using var host = new AgentHost(probe.Postgres, probe.Caller, probe.Embeddings, probe.LoggerFactory);
        var toolName = host.ToolName<TTool>();
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.ToolCall(toolName, arguments(probe)));
        host.LlmClient.Replies.Enqueue(messages => FakeLlmClient.Text(
            string.Join(Environment.NewLine, FakeLlmClient.ToolResults(messages)) + $" [[{probe.DocumentId}]]"));

        var answer = (await host.AskAsync(Question)).Value;

        var toolResults = FakeLlmClient.ToolResults(host.LlmClient.Requests[^1].Messages);
        return string.Join(Environment.NewLine, toolResults) + answer.Text + JsonSerializer.Serialize(answer.Citations);
    }
}
