using AwesomeAssertions;
using Backend.Application.Llm;
using Backend.Domain.Agent;
using Xunit;

namespace Backend.Application.Tests.Llm;

public sealed class LlmCostsTests
{
    private static readonly LlmModelOptions Model = new()
    {
        Id = "model",
        ModelId = "model",
        DisplayName = "Model",
        InputPricePerMillionTokens = 2m,
        OutputPricePerMillionTokens = 10m,
        CacheWritePricePerMillionTokens = 2.5m,
        CacheReadPricePerMillionTokens = 0.2m,
    };

    [Fact]
    public void Prices_every_kind_of_token_with_its_own_price()
    {
        var usage = new AgentTokenUsage(InputTokens: 1_000_000, OutputTokens: 100_000, CacheWriteTokens: 200_000, CacheReadTokens: 400_000);

        var cost = LlmCosts.EstimateUsd(Model, usage);

        cost.Should().Be((400_000 * 2m + 100_000 * 10m + 200_000 * 2.5m + 400_000 * 0.2m) / 1_000_000m);
    }

    [Fact]
    public void Costs_nothing_without_tokens()
    {
        LlmCosts.EstimateUsd(Model, new AgentTokenUsage(0, 0, 0, 0)).Should().Be(0m);
    }
}
