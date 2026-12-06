using System.Text.Json.Serialization;
using Backend.Application.Llm;
using Backend.Domain.Agent;

namespace Backend.Agent.Evaluation;

/// <summary>The calls to the model of one answer, the tokens they consumed and their estimated cost.</summary>
/// <param name="Steps">The calls to the model.</param>
/// <param name="InputTokens">The input tokens, those written to and read from the prompt cache included.</param>
/// <param name="OutputTokens">The output tokens.</param>
/// <param name="CacheWriteTokens">The input tokens written to the prompt cache.</param>
/// <param name="CacheReadTokens">The input tokens read from the prompt cache.</param>
/// <param name="CostUsd">The cost estimated with the prices of the catalog, in US dollars.</param>
internal sealed record CaseUsage(
    int Steps, long InputTokens, long OutputTokens, long CacheWriteTokens, long CacheReadTokens, decimal CostUsd)
{
    private const decimal TokensPerPrice = 1_000_000m;

    /// <summary>The tokens of the input and of the output.</summary>
    [JsonIgnore]
    public long TotalTokens => InputTokens + OutputTokens;

    /// <summary>Sums the steps of an agent request and estimates their cost.</summary>
    /// <param name="request">The agent request, with its steps.</param>
    /// <param name="model">The model of the request, with its prices.</param>
    /// <returns>The usage of the request.</returns>
    public static CaseUsage Of(AgentRequest request, LlmModelOptions model)
    {
        var input = request.Steps.Sum(step => step.InputTokens);
        var output = request.Steps.Sum(step => step.OutputTokens);
        var cacheWrite = request.Steps.Sum(step => step.CacheWriteTokens);
        var cacheRead = request.Steps.Sum(step => step.CacheReadTokens);
        var cost = ((input - cacheWrite - cacheRead) * model.InputPricePerMillionTokens
            + output * model.OutputPricePerMillionTokens
            + cacheWrite * model.CacheWritePricePerMillionTokens
            + cacheRead * model.CacheReadPricePerMillionTokens) / TokensPerPrice;
        return new CaseUsage(request.Steps.Count, input, output, cacheWrite, cacheRead, cost);
    }
}
