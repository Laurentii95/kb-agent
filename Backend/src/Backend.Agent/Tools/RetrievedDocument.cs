namespace Backend.Agent.Tools;

/// <summary>A document a tool returned content or metadata of.</summary>
/// <param name="Id">The document.</param>
/// <param name="Name">The name of the document.</param>
public sealed record RetrievedDocument(Guid Id, string Name);
