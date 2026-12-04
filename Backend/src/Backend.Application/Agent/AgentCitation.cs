namespace Backend.Application.Agent;

/// <summary>A document an answer of the agent cites.</summary>
/// <param name="DocumentId">The document.</param>
/// <param name="DocumentName">The name of the document when the answer was written.</param>
public sealed record AgentCitation(Guid DocumentId, string DocumentName);
