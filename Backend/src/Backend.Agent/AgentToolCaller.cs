using System.Text.Json;
using Backend.Agent.Tools;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Agent;
using Microsoft.Extensions.AI;

namespace Backend.Agent;

/// <summary>Runs the tool calls of the model on behalf of the current user.</summary>
public sealed class AgentToolCaller
{
    private const string UnknownTool = "The tool does not exist.";

    private readonly ICurrentUser _currentUser;

    private readonly Dictionary<string, IAgentTool> _tools;

    public AgentToolCaller(ICurrentUser currentUser, IEnumerable<IAgentTool> tools)
    {
        _currentUser = currentUser;
        _tools = tools.ToDictionary(tool => tool.Declaration.Name);
        Declarations = [.. _tools.Values.Select(tool => tool.Declaration), ExpensiveRequestFlag.Declaration];
    }

    /// <summary>The declarations of the tools, in registration order, then the flag of expensive requests, as sent to the model.</summary>
    public IReadOnlyList<AITool> Declarations { get; }

    /// <summary>
    /// Runs the calls of a reply of the model in order, recording on the request the documents they returned; a flag of
    /// an expensive request is answered as confirmed.
    /// </summary>
    /// <param name="request">The request the calls belong to.</param>
    /// <param name="calls">The tool calls of the reply.</param>
    /// <param name="retrieved">The documents retrieved so far by the request, by id with their name; the returned ones are added.</param>
    /// <param name="cancellationToken">Cancels the calls.</param>
    /// <returns>The result of every call, in order, for the model.</returns>
    public async Task<IList<AIContent>> CallAsync(
        AgentRequest request, IReadOnlyList<FunctionCallContent> calls, Dictionary<Guid, string> retrieved, CancellationToken cancellationToken)
    {
        List<AIContent> results = [];
        foreach (var call in calls)
        {
            var result = await CallToolAsync(call, cancellationToken);
            foreach (var document in result.Documents)
            {
                retrieved.TryAdd(document.Id, document.Name);
            }

            request.RecordDocuments(result.Documents.Select(document => document.Id), AgentDocumentAccess.Retrieved);
            results.Add(new FunctionResultContent(call.CallId, result.Content));
        }

        return results;
    }

    private async Task<AgentToolResult> CallToolAsync(FunctionCallContent call, CancellationToken cancellationToken)
    {
        if (call.Name == ExpensiveRequestFlag.Name)
        {
            return new AgentToolResult(ExpensiveRequestFlag.ConfirmedResult, []);
        }

        if (!_tools.TryGetValue(call.Name, out var tool))
        {
            return AgentToolResult.Error(UnknownTool);
        }

        using var activity = AgentTelemetry.StartToolCall(call.Name);
        var arguments = JsonSerializer.SerializeToElement(call.Arguments ?? new Dictionary<string, object?>(), AgentJson.Options);
        return await tool.InvokeAsync(_currentUser, arguments, cancellationToken);
    }
}
