namespace Backend.Domain.Agent;

/// <summary>A document a request to the agent used, and how; the document may since have been deleted.</summary>
public sealed class AgentRequestDocument
{
    private AgentRequestDocument()
    {
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public Guid AgentRequestId { get; private set; }

    public Guid DocumentId { get; private set; }

    public AgentDocumentAccess Access { get; private set; }

    internal static AgentRequestDocument Create(AgentRequest request, Guid documentId, AgentDocumentAccess access) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            TenantId = request.TenantId,
            AgentRequestId = request.Id,
            DocumentId = documentId,
            Access = access,
        };
}
