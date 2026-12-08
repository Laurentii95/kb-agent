using Backend.Domain.Agent;
using Microsoft.Extensions.AI;

namespace Backend.Agent;

/// <summary>A request to the agent ready to run, new or resumed, with the conversation it sends to the model.</summary>
/// <param name="Request">The request, running.</param>
/// <param name="Messages">The conversation sent to the model so far; the next steps add to it.</param>
/// <param name="Retrieved">The documents retrieved so far, by id with their name.</param>
/// <param name="Confirmed">Whether the user confirmed the cost, so the request may use the whole token budget.</param>
public sealed record AgentRun(AgentRequest Request, List<ChatMessage> Messages, Dictionary<Guid, string> Retrieved, bool Confirmed);
