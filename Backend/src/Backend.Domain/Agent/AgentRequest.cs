using Backend.Domain.Audit;

namespace Backend.Domain.Agent;

/// <summary>
/// A request to the agent: who asked, with which model, the tokens of each step and the documents it used; never the
/// question, the answer or document content.
/// </summary>
public sealed class AgentRequest
{
    private readonly List<AgentRequestStep> _steps = [];

    private readonly List<AgentRequestDocument> _documents = [];

    private AgentRequest()
    {
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public AuditActorType ActorType { get; private set; }

    public Guid ActorId { get; private set; }

    /// <summary>The catalog id of the model that answers.</summary>
    public string ModelId { get; private set; } = string.Empty;

    public AgentRequestStatus Status { get; private set; }

    public DateTimeOffset StartedAt { get; private set; }

    /// <summary>When the request completed or failed; <see langword="null"/> while it is running.</summary>
    public DateTimeOffset? CompletedAt { get; private set; }

    /// <summary>The calls to the model, in order.</summary>
    public IReadOnlyList<AgentRequestStep> Steps => _steps;

    /// <summary>The documents used, each once per kind of access.</summary>
    public IReadOnlyList<AgentRequestDocument> Documents => _documents;

    /// <summary>The tokens of all the steps so far.</summary>
    public AgentTokenUsage Usage => new(
        _steps.Sum(step => step.InputTokens),
        _steps.Sum(step => step.OutputTokens),
        _steps.Sum(step => step.CacheWriteTokens),
        _steps.Sum(step => step.CacheReadTokens));

    /// <summary>Starts a request with a new identifier.</summary>
    /// <param name="tenantId">The tenant whose documents the agent searches.</param>
    /// <param name="actor">Who asked, and their identifier.</param>
    /// <param name="modelId">The catalog id of the model that answers.</param>
    /// <param name="startedAt">The current time.</param>
    /// <returns>The new request, running.</returns>
    public static AgentRequest Start(Guid tenantId, (AuditActorType Type, Guid Id) actor, string modelId, DateTimeOffset startedAt) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            ActorType = actor.Type,
            ActorId = actor.Id,
            ModelId = modelId,
            Status = AgentRequestStatus.Running,
            StartedAt = startedAt,
        };

    /// <summary>Records a call to the model, after the previous ones.</summary>
    /// <param name="usage">The tokens the call consumed.</param>
    public void RecordStep(AgentTokenUsage usage) => _steps.Add(AgentRequestStep.Create(this, _steps.Count, usage));

    /// <summary>Records documents the request used; a document already recorded with the same access is not repeated.</summary>
    /// <param name="documentIds">The documents.</param>
    /// <param name="access">How the request used them.</param>
    public void RecordDocuments(IEnumerable<Guid> documentIds, AgentDocumentAccess access)
    {
        var recorded = _documents.Where(document => document.Access == access).Select(document => document.DocumentId).ToHashSet();
        foreach (var documentId in documentIds.Where(recorded.Add))
        {
            _documents.Add(AgentRequestDocument.Create(this, documentId, access));
        }
    }

    /// <summary>Marks the request as answered.</summary>
    /// <param name="completedAt">The current time.</param>
    public void Complete(DateTimeOffset completedAt)
    {
        Status = AgentRequestStatus.Completed;
        CompletedAt = completedAt;
    }

    /// <summary>Pauses the running request until its user confirms the cost of going on.</summary>
    public void AwaitConfirmation() => Status = AgentRequestStatus.AwaitingConfirmation;

    /// <summary>Lets the request run again after its user confirmed the cost.</summary>
    public void Resume() => Status = AgentRequestStatus.Running;

    /// <summary>Marks the paused request as never resumed, since a new request answers in its place.</summary>
    /// <param name="completedAt">The current time.</param>
    public void Abandon(DateTimeOffset completedAt)
    {
        Status = AgentRequestStatus.Abandoned;
        CompletedAt = completedAt;
    }

    /// <summary>Marks the request as stopped without an answer.</summary>
    /// <param name="completedAt">The current time.</param>
    public void Fail(DateTimeOffset completedAt)
    {
        Status = AgentRequestStatus.Failed;
        CompletedAt = completedAt;
    }
}
