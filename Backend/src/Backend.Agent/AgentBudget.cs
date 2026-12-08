using Backend.Application.Agent;
using Backend.Application.Llm;
using Backend.Domain.Agent;
using Microsoft.Extensions.AI;

namespace Backend.Agent;

/// <summary>Projects the tokens of the next steps of a request to the agent, and estimates their cost.</summary>
internal static class AgentBudget
{
    private const int CharactersPerToken = 4;

    private const int TypicalToolResultTokens = 5_000;

    private const int CostDecimals = 4;

    /// <summary>Projects the tokens the request will have used once its next step is done.</summary>
    /// <param name="request">The request, with at least one step.</param>
    /// <param name="messages">The conversation the next step sends, ending with the results of the last tool calls, if any.</param>
    /// <param name="maxOutputTokens">The largest number of tokens the model writes in one step.</param>
    /// <returns>The tokens of the steps so far and of the next one, input and output together.</returns>
    public static long ProjectedTokens(AgentRequest request, IReadOnlyList<ChatMessage> messages, int maxOutputTokens)
    {
        var usage = request.Usage;
        return usage.InputTokens + usage.OutputTokens + NextInputTokens(request, messages) + maxOutputTokens;
    }

    /// <summary>Projects the largest number of tokens the next step of the request can use.</summary>
    /// <param name="request">The request, with or without steps.</param>
    /// <param name="messages">The conversation the next step sends.</param>
    /// <param name="maxOutputTokens">The largest number of tokens the model writes in one step.</param>
    /// <returns>The input tokens of the next step, without the prompt cache, and the largest output.</returns>
    public static AgentTokenUsage NextStepUsage(AgentRequest request, IReadOnlyList<ChatMessage> messages, int maxOutputTokens)
    {
        var input = request.Steps.Count == 0
            ? messages.Sum(message => (long)message.Text.Length) / CharactersPerToken
            : NextInputTokens(request, messages);
        return new AgentTokenUsage(input, maxOutputTokens, 0, 0);
    }

    /// <summary>Estimates the cost of a paused request: what it spent, and the most it can spend once confirmed.</summary>
    /// <param name="request">The paused request.</param>
    /// <param name="messages">The conversation the next step sends.</param>
    /// <param name="model">The model of the request, with its prices.</param>
    /// <param name="options">The limits of the agent.</param>
    /// <param name="reason">Why the request paused.</param>
    /// <returns>The cost to confirm.</returns>
    public static AgentConfirmation Confirmation(
        AgentRequest request, IReadOnlyList<ChatMessage> messages, LlmModelOptions model, AgentOptions options, AgentConfirmationReason reason)
    {
        var usage = request.Usage;
        var spent = LlmCosts.EstimateUsd(model, usage);
        var remaining = RemainingUsage(request, messages, options);
        return new AgentConfirmation(
            request.Id,
            reason,
            decimal.Round(spent, CostDecimals, MidpointRounding.AwayFromZero),
            decimal.Round(spent + LlmCosts.EstimateUsd(model, remaining), CostDecimals, MidpointRounding.ToPositiveInfinity));
    }

    private static AgentTokenUsage RemainingUsage(AgentRequest request, IReadOnlyList<ChatMessage> messages, AgentOptions options)
    {
        var steps = Math.Max(options.MaxSteps - request.Steps.Count, 0);
        var nextInput = NextInputTokens(request, messages);
        var growth = Math.Max(nextInput - request.Steps[^1].InputTokens, TypicalToolResultTokens);
        var input = steps * nextInput + growth * steps * (steps - 1) / 2;
        var output = (long)steps * options.MaxOutputTokens;
        var used = request.Usage.InputTokens + request.Usage.OutputTokens;
        var allowed = Math.Max(options.MaxTokenBudget - used, 0);
        if (input + output <= allowed)
        {
            return new AgentTokenUsage(input, output, 0, 0);
        }

        var scaledOutput = allowed * output / (input + output);
        return new AgentTokenUsage(allowed - scaledOutput, scaledOutput, 0, 0);
    }

    private static long NextInputTokens(AgentRequest request, IReadOnlyList<ChatMessage> messages)
    {
        var last = request.Steps[^1];
        var resultCharacters = messages.Count > 0 && messages[^1].Role == ChatRole.Tool
            ? messages[^1].Contents.OfType<FunctionResultContent>().Sum(result => (long)(result.Result?.ToString()?.Length ?? 0))
            : 0;
        return last.InputTokens + last.OutputTokens + resultCharacters / CharactersPerToken;
    }
}
