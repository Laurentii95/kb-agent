using Backend.Application.Agent;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Agent;
using Backend.Domain.Audit;
using Backend.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;

namespace Backend.Agent;

/// <summary>
/// Starts the requests to the agent, and resumes the paused ones whose cost the user confirmed, from their checkpoint
/// when it can still be used, or from the start otherwise.
/// </summary>
public sealed class AgentRuns
{
    private readonly IAppDbContext _dbContext;

    private readonly IAgentCheckpoints _checkpoints;

    private readonly ICurrentUser _currentUser;

    private readonly TimeProvider _timeProvider;

    public AgentRuns(IAppDbContext dbContext, IAgentCheckpoints checkpoints, ICurrentUser currentUser, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _checkpoints = checkpoints;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    /// <summary>Starts a new request of the current user, not confirmed.</summary>
    /// <param name="user">The user who asks, in their active tenant.</param>
    /// <param name="modelId">The catalog id of the model that answers.</param>
    /// <param name="conversation">The conversation the first step sends.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The new run.</returns>
    public async Task<AgentRun> StartAsync(
        (Guid UserId, Guid TenantId) user, string modelId, List<ChatMessage> conversation, CancellationToken cancellationToken) =>
        await NewRunAsync(user, modelId, conversation, confirmed: false, cancellationToken);

    /// <summary>
    /// Resumes a paused request of the current user whose cost they confirmed. It starts over, still confirmed, when
    /// its checkpoint expired, its model changed, the question or the earlier turns differ, or the user can no longer
    /// read a document it retrieved.
    /// </summary>
    /// <param name="user">The user who asks, in their active tenant.</param>
    /// <param name="modelId">The catalog id of the model that answers now.</param>
    /// <param name="conversation">The conversation the first step of the question sends now.</param>
    /// <param name="agentRequestId">The paused request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The confirmed run, or an error when the request is not a paused request of the user.</returns>
    public async Task<Result<AgentRun>> ResumeAsync(
        (Guid UserId, Guid TenantId) user,
        string modelId,
        List<ChatMessage> conversation,
        Guid agentRequestId,
        CancellationToken cancellationToken)
    {
        var paused = await _dbContext.AgentRequests
            .Include(request => request.Steps)
            .Include(request => request.Documents)
            .FirstOrDefaultAsync(
                request => request.Id == agentRequestId
                    && request.ActorType == AuditActorType.User
                    && request.ActorId == user.UserId
                    && request.Status == AgentRequestStatus.AwaitingConfirmation,
                cancellationToken);
        if (paused is null)
        {
            return AgentErrors.ConfirmationNotFound;
        }

        var messages = await _checkpoints.TakeAsync(_currentUser, paused.Id, _timeProvider.GetUtcNow(), cancellationToken);
        if (messages is not null
            && paused.ModelId == modelId
            && Continues(messages, conversation)
            && !await RetrievedUnreadableAsync(user.UserId, paused.Id, cancellationToken))
        {
            paused.Resume();
            await _dbContext.SaveChangesAsync(cancellationToken);
            return new AgentRun(paused, [.. messages], await RetrievedAsync(paused, cancellationToken), Confirmed: true);
        }

        paused.Abandon(_timeProvider.GetUtcNow());
        return await NewRunAsync(user, modelId, conversation, confirmed: true, cancellationToken);
    }

    private async Task<AgentRun> NewRunAsync(
        (Guid UserId, Guid TenantId) user, string modelId, List<ChatMessage> conversation, bool confirmed, CancellationToken cancellationToken)
    {
        var request = AgentRequest.Start(user.TenantId, (AuditActorType.User, user.UserId), modelId, _timeProvider.GetUtcNow());
        _dbContext.AgentRequests.Add(request);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return new AgentRun(request, conversation, [], confirmed);
    }

    private static bool Continues(IReadOnlyList<ChatMessage> messages, IReadOnlyList<ChatMessage> conversation) =>
        messages.Count >= conversation.Count
        && conversation.Select((message, index) => message.Role == messages[index].Role && message.Text == messages[index].Text)
            .All(same => same);

    private Task<bool> RetrievedUnreadableAsync(Guid userId, Guid agentRequestId, CancellationToken cancellationToken) =>
        _dbContext.RequestsRetrievingUnreadableDocuments(userId).AnyAsync(id => id == agentRequestId, cancellationToken);

    private async Task<Dictionary<Guid, string>> RetrievedAsync(AgentRequest request, CancellationToken cancellationToken)
    {
        var ids = request.Documents
            .Where(document => document.Access == AgentDocumentAccess.Retrieved)
            .Select(document => document.DocumentId)
            .ToList();
        return await _dbContext.Documents
            .Where(document => ids.Contains(document.Id))
            .ToDictionaryAsync(document => document.Id, document => document.Name, cancellationToken);
    }
}
