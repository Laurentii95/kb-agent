using Backend.Domain.Agent;

namespace Backend.Application.Llm;

/// <summary>The cost of the tokens consumed by the models, estimated with the prices of the catalog.</summary>
public static class LlmCosts
{
    private const decimal TokensPerPrice = 1_000_000m;

    /// <summary>Estimates the cost of the tokens a model consumed.</summary>
    /// <param name="model">The model, with its prices.</param>
    /// <param name="usage">The tokens consumed.</param>
    /// <returns>The estimated cost, in US dollars.</returns>
    public static decimal EstimateUsd(LlmModelOptions model, AgentTokenUsage usage) =>
        ((usage.InputTokens - usage.CacheWriteTokens - usage.CacheReadTokens) * model.InputPricePerMillionTokens
            + usage.OutputTokens * model.OutputPricePerMillionTokens
            + usage.CacheWriteTokens * model.CacheWritePricePerMillionTokens
            + usage.CacheReadTokens * model.CacheReadPricePerMillionTokens) / TokensPerPrice;
}
