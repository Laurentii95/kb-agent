using Backend.Application.Common.Abstractions;
using Backend.Application.Llm;
using Backend.Domain.Agent;
using Backend.Domain.Common;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace Backend.Agent;

/// <summary>Calls the model for the steps of the requests to the agent, within the usage limits of the active tenant and of the user.</summary>
public sealed class AgentModelCaller
{
    private readonly ILlmClient _llmClient;

    private readonly ITenantUsageMeter _usageMeter;

    private readonly AgentOptions _options;

    public AgentModelCaller(ILlmClient llmClient, ITenantUsageMeter usageMeter, IOptions<AgentOptions> options)
    {
        _llmClient = llmClient;
        _usageMeter = usageMeter;
        _options = options.Value;
    }

    /// <summary>
    /// Calls the model for the next step of a request, when the largest cost of the step fits in the usage limits of the
    /// tenant and of the user, and records on the request the tokens it consumed; both are charged with the estimated
    /// cost of those tokens.
    /// </summary>
    /// <param name="request">The request the step belongs to.</param>
    /// <param name="messages">The conversation the step sends.</param>
    /// <param name="model">The model of the request, with its prices.</param>
    /// <param name="options">The options of the call, with the tools the model may use.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The response of the model; the error of the usage limit the step would exceed.</returns>
    public async Task<Result<ChatResponse>> CallAsync(
        AgentRequest request, IReadOnlyList<ChatMessage> messages, LlmModelOptions model, ChatOptions options, CancellationToken cancellationToken)
    {
        var largestCost = LlmCosts.EstimateUsd(model, AgentBudget.NextStepUsage(request, messages, _options.MaxOutputTokens));
        var reserved = await _usageMeter.TryReserveAsync(largestCost, cancellationToken);
        if (!reserved.IsSuccess)
        {
            return reserved.Error;
        }

        var reservation = reserved.Value;
        var cost = 0m;
        try
        {
            using var activity = AgentTelemetry.StartStep(request.Steps.Count);
            var response = await _llmClient.GetResponseAsync(request.ModelId, messages, options, cancellationToken);
            var usage = UsageOf(response.Usage);
            request.RecordStep(usage);
            AgentTelemetry.RecordStep(activity, request.ModelId, usage);
            cost = LlmCosts.EstimateUsd(model, usage);
            return response;
        }
        finally
        {
            await _usageMeter.SettleAsync(reservation, cost, CancellationToken.None);
        }
    }

    private static AgentTokenUsage UsageOf(UsageDetails? usage)
    {
        long cacheWriteTokens = 0;
        usage?.AdditionalCounts?.TryGetValue(LlmUsageCounts.CacheWriteInputTokens, out cacheWriteTokens);
        return new AgentTokenUsage(
            usage?.InputTokenCount ?? 0, usage?.OutputTokenCount ?? 0, cacheWriteTokens, usage?.CachedInputTokenCount ?? 0);
    }
}
