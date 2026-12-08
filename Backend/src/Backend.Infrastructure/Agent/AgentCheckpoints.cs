using System.Text.Json;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Agent;
using Backend.Domain.Audit;
using Backend.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;

namespace Backend.Infrastructure.Agent;

/// <summary>Keeps the conversations of the paused requests to the agent in the application database, encrypted with the Data Protection key ring.</summary>
public sealed class AgentCheckpoints : IAgentCheckpoints
{
    private const string Purpose = "Backend.Agent.Checkpoint";

    private readonly AppDbContext _dbContext;

    private readonly IDataProtector _protector;

    public AgentCheckpoints(AppDbContext dbContext, IDataProtectionProvider dataProtectionProvider)
    {
        _dbContext = dbContext;
        _protector = dataProtectionProvider.CreateProtector(Purpose);
    }

    public void Add(AgentRequest request, IReadOnlyList<ChatMessage> messages, DateTimeOffset expiresAt)
    {
        var state = _protector.Protect(JsonSerializer.Serialize(messages, AIJsonUtilities.DefaultOptions));
        _dbContext.AgentRequestCheckpoints.Add(AgentRequestCheckpoint.Create(request, state, expiresAt));
    }

    public async Task<IReadOnlyList<ChatMessage>?> TakeAsync(
        ICurrentUser user, Guid agentRequestId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (user.UserId is not { } userId)
        {
            return null;
        }

        var checkpoint = await (
            from candidate in _dbContext.AgentRequestCheckpoints
            join request in _dbContext.AgentRequests on candidate.AgentRequestId equals request.Id
            where candidate.AgentRequestId == agentRequestId
                && request.ActorType == AuditActorType.User
                && request.ActorId == userId
            select candidate).FirstOrDefaultAsync(cancellationToken);
        if (checkpoint is null)
        {
            return null;
        }

        _dbContext.AgentRequestCheckpoints.Remove(checkpoint);
        return checkpoint.ExpiresAt > now ? Read(checkpoint.ProtectedState) : null;
    }

    public Task DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken) =>
        _dbContext.AgentRequestCheckpoints
            .Where(checkpoint => checkpoint.ExpiresAt <= now)
            .ExecuteDeleteAsync(cancellationToken);

    private List<ChatMessage> Read(string protectedState)
    {
        var messages = JsonSerializer.Deserialize<List<ChatMessage>>(_protector.Unprotect(protectedState), AIJsonUtilities.DefaultOptions) ?? [];
        foreach (var message in messages)
        {
            RestoreTextResults(message.Contents);
        }

        return messages;
    }

    private static void RestoreTextResults(IList<AIContent> contents)
    {
        for (var index = 0; index < contents.Count; index++)
        {
            if (contents[index] is FunctionResultContent { Result: JsonElement { ValueKind: JsonValueKind.String } text } result)
            {
                contents[index] = new FunctionResultContent(result.CallId, text.GetString());
            }
        }
    }
}
