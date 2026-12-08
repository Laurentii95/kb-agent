using Backend.Domain.Agent;
using Backend.Domain.Audit;
using Backend.Domain.Conversations;
using Xunit;

namespace Backend.Testing;

/// <summary>Creates conversations with answered questions, as asking the agent leaves them.</summary>
public static class StoredConversations
{
    /// <summary>Creates a conversation of a user with its turns, one minute apart, each answered by a completed request to the agent.</summary>
    /// <param name="postgres">The shared test database.</param>
    /// <param name="owner">The user who owns the conversation, acting in their tenant.</param>
    /// <param name="turns">The questions and answers, oldest first, with the documents each answer used.</param>
    /// <returns>The new conversation, with the messages of its turns.</returns>
    public static async Task<Conversation> CreateConversationAsync(
        this PostgresFixture postgres, TestUser owner, IReadOnlyList<StoredTurn> turns)
    {
        var conversation = Conversation.Start(owner.ActiveTenantId, owner.Id, turns[0].Question, DateTimeOffset.UnixEpoch);
        await using var context = postgres.CreateDbContext(owner);
        foreach (var (turn, index) in turns.Select((turn, index) => (turn, index)))
        {
            var askedAt = DateTimeOffset.UnixEpoch.AddMinutes(index);
            var request = AgentRequest.Start(owner.ActiveTenantId, (AuditActorType.User, owner.Id), TestLlmModels.Fast, askedAt);
            request.RecordDocuments(turn.Retrieved, AgentDocumentAccess.Retrieved);
            request.RecordDocuments(turn.Cited ?? [], AgentDocumentAccess.Cited);
            request.Complete(askedAt.AddSeconds(1));
            context.AgentRequests.Add(request);
            conversation.AddTurn(turn.Question, askedAt, turn.Answer, request.Id, TestLlmModels.Fast, askedAt.AddSeconds(1));
        }

        context.Conversations.Add(conversation);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return conversation;
    }

    /// <summary>A question of a stored conversation and its answer.</summary>
    /// <param name="Question">The question.</param>
    /// <param name="Answer">The answer of the agent.</param>
    /// <param name="Retrieved">The documents the tools returned while answering.</param>
    /// <param name="Cited">The documents the answer cites; none when not given.</param>
    public sealed record StoredTurn(string Question, string Answer, IReadOnlyList<Guid> Retrieved, IReadOnlyList<Guid>? Cited = null);
}
