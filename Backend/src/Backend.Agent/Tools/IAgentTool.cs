using System.Text.Json;
using Backend.Application.Common.Abstractions;
using Microsoft.Extensions.AI;

namespace Backend.Agent.Tools;

/// <summary>A read-only tool the model can call; it returns only what the user it runs for is allowed to read.</summary>
public interface IAgentTool
{
    /// <summary>The name, the description and the parameters of the tool, as declared to the model; the same on every request.</summary>
    public AIFunctionDeclaration Declaration { get; }

    /// <summary>Runs the tool on behalf of a user, with the arguments chosen by the model.</summary>
    /// <param name="user">The user the agent answers; the tool filters by their tenant and the collections they can read.</param>
    /// <param name="arguments">The arguments of the call, as written by the model.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The result for the model, or the reason the call failed, with the documents it returned.</returns>
    public Task<AgentToolResult> InvokeAsync(ICurrentUser user, JsonElement arguments, CancellationToken cancellationToken);
}
