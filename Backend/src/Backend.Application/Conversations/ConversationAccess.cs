using Backend.Application.Agent;
using Backend.Application.Common.Abstractions;
using Backend.Application.Documents;
using Backend.Domain.Agent;
using Backend.Domain.Conversations;
using Backend.Domain.Documents;

namespace Backend.Application.Conversations;

/// <summary>
/// The access rules of the conversations: a conversation is seen only by its owner, and an answer is hidden as soon as
/// its owner can no longer read one of the documents it retrieved.
/// </summary>
public static class ConversationAccess
{
    /// <summary>Queries the conversations of the active tenant owned by a user.</summary>
    /// <param name="dbContext">The data of the active tenant.</param>
    /// <param name="userId">The owner of the conversations.</param>
    /// <returns>The conversations of the user, as a query to compose.</returns>
    public static IQueryable<Conversation> ConversationsOwnedBy(this IAppDbContext dbContext, Guid userId) =>
        OwnedBy(dbContext, userId);

    /// <summary>
    /// Queries the messages of a conversation owned by a user, in the order they were written, each with whether it is
    /// hidden from the user.
    /// </summary>
    /// <param name="dbContext">The data of the active tenant.</param>
    /// <param name="userId">The owner of the conversation.</param>
    /// <param name="conversationId">The conversation.</param>
    /// <returns>The messages, none when the user does not own the conversation, as a query to compose.</returns>
    public static IQueryable<CheckedMessage> CheckedMessagesOf(this IAppDbContext dbContext, Guid userId, Guid conversationId)
    {
        var readable = dbContext.ReadableDocumentsBy(userId)
            .Where(candidate => candidate.Document.Status == DocumentStatus.Ready)
            .Select(candidate => candidate.Document.Id);
        return from message in dbContext.ConversationMessages
               join conversation in OwnedBy(dbContext, userId) on message.ConversationId equals conversation.Id
               where conversation.Id == conversationId
               orderby message.CreatedAt, message.Role, message.Id
               select new CheckedMessage
               {
                   Message = message,
                   Hidden = message.Role == ConversationMessageRole.Assistant
                       && (message.AgentRequestId == null
                           || dbContext.AgentRequests
                               .Where(request => request.Id == message.AgentRequestId)
                               .SelectMany(request => request.Documents)
                               .Any(document => document.Access == AgentDocumentAccess.Retrieved
                                   && !readable.Contains(document.DocumentId))),
               };
    }

    /// <summary>Pairs the questions of a conversation with their answers, leaving out the turns whose answer is hidden.</summary>
    /// <param name="messages">The messages of the conversation, in the order they were written.</param>
    /// <returns>The turns the model may see, oldest first.</returns>
    public static IReadOnlyList<ConversationTurn> VisibleTurns(IReadOnlyList<CheckedMessage> messages) =>
        messages.Zip(messages.Skip(1))
            .Where(pair => pair.First.Message.Role == ConversationMessageRole.User
                && pair.Second.Message.Role == ConversationMessageRole.Assistant
                && !pair.Second.Hidden)
            .Select(pair => new ConversationTurn(pair.First.Message.Content, pair.Second.Message.Content))
            .ToList();

    private static IQueryable<Conversation> OwnedBy(IAppDbContext dbContext, Guid userId) =>
        dbContext.Conversations.Where(conversation =>
            conversation.OwnerType == ConversationOwnerType.User && conversation.OwnerId == userId);
}
