namespace Backend.Domain.Agent;

/// <summary>How a request to the agent used a document.</summary>
public enum AgentDocumentAccess : short
{
    /// <summary>A tool returned content or metadata of the document to the model.</summary>
    Retrieved = 1,

    /// <summary>The answer cites the document.</summary>
    Cited = 2,
}
