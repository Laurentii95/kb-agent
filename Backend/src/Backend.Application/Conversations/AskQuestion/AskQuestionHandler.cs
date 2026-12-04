using Backend.Application.Agent;
using Backend.Application.Common.Abstractions;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using Backend.Domain.Conversations;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Backend.Application.Conversations.AskQuestion;

/// <summary>
/// Asks the agent a question with the turns of the conversation its owner may still see, and stores the question with
/// the answer only once the agent has answered.
/// </summary>
public sealed class AskQuestionHandler : IRequestHandler<AskQuestionCommand, Result<ConversationTurnDto>>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    private readonly IAgent _agent;

    private readonly TimeProvider _timeProvider;

    public AskQuestionHandler(ICurrentUser currentUser, IAppDbContext dbContext, IAgent agent, TimeProvider timeProvider)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
        _agent = agent;
        _timeProvider = timeProvider;
    }

    public async Task<Result<ConversationTurnDto>> Handle(AskQuestionCommand request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { UserId: { } userId, TenantId: { } tenantId })
        {
            return AccountErrors.SessionInvalid;
        }

        var (conversation, history) = await ContinuedAsync(userId, request.ConversationId, cancellationToken);
        if (request.ConversationId is not null && conversation is null)
        {
            return ConversationErrors.NotFound;
        }

        var question = ConversationRules.NormalizeQuestion(request.Question);
        var askedAt = _timeProvider.GetUtcNow();
        var answer = await _agent.AskAsync(history, question, cancellationToken);
        if (!answer.IsSuccess)
        {
            return answer.Error;
        }

        conversation ??= Start(tenantId, userId, question, askedAt);
        var (asked, answered) = conversation.AddTurn(
            question, askedAt, answer.Value.Text, answer.Value.AgentRequestId, _timeProvider.GetUtcNow());
        await _dbContext.SaveChangesAsync(cancellationToken);
        return new ConversationTurnDto(
            conversation.Id,
            conversation.Title,
            ConversationMessageDto.Visible(asked, []),
            ConversationMessageDto.Visible(answered, answer.Value.Citations));
    }

    private async Task<(Conversation? Conversation, IReadOnlyList<ConversationTurn> History)> ContinuedAsync(
        Guid userId, Guid? conversationId, CancellationToken cancellationToken)
    {
        if (conversationId is not { } id)
        {
            return (null, []);
        }

        var conversation = await _dbContext.ConversationsOwnedBy(userId)
            .FirstOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);
        if (conversation is null)
        {
            return (null, []);
        }

        var messages = await _dbContext.CheckedMessagesOf(userId, id).AsNoTracking().ToListAsync(cancellationToken);
        return (conversation, ConversationAccess.VisibleTurns(messages));
    }

    private Conversation Start(Guid tenantId, Guid userId, string question, DateTimeOffset askedAt)
    {
        var conversation = Conversation.Start(tenantId, userId, question, askedAt);
        _dbContext.Conversations.Add(conversation);
        return conversation;
    }
}
