namespace Backend.Application.Agent;

/// <summary>A question asked earlier in a conversation and the answer the agent gave.</summary>
/// <param name="Question">The question of the user.</param>
/// <param name="Answer">The answer of the agent, in markdown, with its citation markers.</param>
public sealed record ConversationTurn(string Question, string Answer);
