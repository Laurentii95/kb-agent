using System.Diagnostics;
using System.Diagnostics.Metrics;
using Backend.Domain.Agent;

namespace Backend.Agent;

/// <summary>The traces and the metrics of the agent: ids, counts and model ids, never content.</summary>
internal static class AgentTelemetry
{
    private const string InstrumentationName = "Backend.Agent";

    private const string TokensUnit = "{token}";

    private const string ModelTag = "gen_ai.request.model";

    private const string ToolTag = "gen_ai.tool.name";

    private const string StatusTag = "agent.request.status";

    private static readonly ActivitySource Source = new(InstrumentationName);

    private static readonly Meter Meter = new(InstrumentationName);

    private static readonly Counter<long> Requests =
        Meter.CreateCounter<long>("agent.requests", description: "Requests to the agent, by outcome.");

    private static readonly Histogram<int> Steps =
        Meter.CreateHistogram<int>("agent.request.steps", description: "Calls to the model per request to the agent.");

    private static readonly Counter<long> InputTokens =
        Meter.CreateCounter<long>("agent.tokens.input", TokensUnit, "Input tokens of the calls to the models, cached ones included.");

    private static readonly Counter<long> OutputTokens =
        Meter.CreateCounter<long>("agent.tokens.output", TokensUnit, "Output tokens of the calls to the models.");

    private static readonly Counter<long> ToolCalls =
        Meter.CreateCounter<long>("agent.tool.calls", description: "Calls of the tools of the agent.");

    /// <summary>Starts the span of a request to the agent.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The span, or <see langword="null"/> when nobody listens.</returns>
    public static Activity? StartRequest(AgentRequest request) =>
        Source.StartActivity("agent request")?.SetTag("agent.request.id", request.Id).SetTag(ModelTag, request.ModelId);

    /// <summary>Starts the span of a call to the model.</summary>
    /// <param name="ordinal">The position of the step in its request, from zero.</param>
    /// <returns>The span, or <see langword="null"/> when nobody listens.</returns>
    public static Activity? StartStep(int ordinal) => Source.StartActivity("agent step")?.SetTag("agent.step", ordinal);

    /// <summary>Records the tokens of a call to the model on its span and in the metrics.</summary>
    /// <param name="step">The span of the call.</param>
    /// <param name="modelId">The catalog id of the model.</param>
    /// <param name="usage">The tokens the call consumed.</param>
    public static void RecordStep(Activity? step, string modelId, AgentTokenUsage usage)
    {
        step?.SetTag("gen_ai.usage.input_tokens", usage.InputTokens)
            .SetTag("gen_ai.usage.output_tokens", usage.OutputTokens)
            .SetTag("agent.usage.cache_write_tokens", usage.CacheWriteTokens)
            .SetTag("agent.usage.cache_read_tokens", usage.CacheReadTokens);
        var model = new KeyValuePair<string, object?>(ModelTag, modelId);
        InputTokens.Add(usage.InputTokens, model);
        OutputTokens.Add(usage.OutputTokens, model);
    }

    /// <summary>Starts the span of a call of a tool and counts it.</summary>
    /// <param name="toolName">The name of a tool of the agent.</param>
    /// <returns>The span, or <see langword="null"/> when nobody listens.</returns>
    public static Activity? StartToolCall(string toolName)
    {
        ToolCalls.Add(1, new KeyValuePair<string, object?>(ToolTag, toolName));
        return Source.StartActivity("agent tool call")?.SetTag(ToolTag, toolName);
    }

    /// <summary>Records the outcome of a request in the metrics.</summary>
    /// <param name="request">The request, completed or failed.</param>
    public static void RecordOutcome(AgentRequest request)
    {
        Requests.Add(1, new KeyValuePair<string, object?>(StatusTag, request.Status.ToString()));
        Steps.Record(request.Steps.Count, new KeyValuePair<string, object?>(ModelTag, request.ModelId));
    }
}
