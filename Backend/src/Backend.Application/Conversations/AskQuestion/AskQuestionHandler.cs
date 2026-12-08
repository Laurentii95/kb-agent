using Backend.Application.Agent;
using Backend.Application.Common.Abstractions;
using Backend.Application.Llm;
using Backend.Domain.Accounts;
using Backend.Domain.Common;
using Backend.Domain.Conversations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Backend.Application.Conversations.AskQuestion;

/// <summary>
/// Asks the agent a question with the turns of the conversation its owner may still see, with the model the user chose,
/// or else the model of the conversation while usable, or the default model; stores the question with the answer and the
/// model that answered only once the agent has answered; a request paused until the user confirms its cost stores nothing.
/// </summary>
public sealed class AskQuestionHandler : IRequestHandler<AskQuestionCommand, Result<AskQuestionOutcome>>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    private readonly IAgent _agent;

    private readonly TimeProvider _timeProvider;

    private readonly LlmModelCatalogOptions _catalog;

    public AskQuestionHandler(
        ICurrentUser currentUser,
        IAppDbContext dbContext,
        IAgent agent,
        TimeProvider timeProvider,
        IOptions<LlmModelCatalogOptions> catalog)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
        _agent = agent;
        _timeProvider = timeProvider;
        _catalog = catalog.Value;
    }

    public async Task<Result<AskQuestionOutcome>> Handle(AskQuestionCommand request, CancellationToken cancellationToken)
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
        var modelId = request.ModelId ?? await ContinuingModelIdAsync(userId, conversation, cancellationToken);
        var outcome = await _agent.AskAsync(history, question, modelId, request.ConfirmedAgentRequestId, cancellationToken);
        if (!outcome.IsSuccess)
        {
            return outcome.Error;
        }

        return outcome.Value switch
        {
            AgentOutcome.Answered answered => new AskQuestionOutcome.Answered(
                await AddTurnAsync(conversation ?? Start(tenantId, userId, question, askedAt), question, askedAt, answered.Answer, cancellationToken)),
            AgentOutcome.ConfirmationRequired paused => new AskQuestionOutcome.ConfirmationRequired(paused.Confirmation),
            _ => throw new InvalidOperationException("The agent produced an unknown outcome."),
        };
    }

    private async Task<ConversationTurnDto> AddTurnAsync(
        Conversation conversation, string question, DateTimeOffset askedAt, AgentAnswer answer, CancellationToken cancellationToken)
    {
        var (asked, answered) = conversation.AddTurn(
            question, askedAt, answer.Text, answer.AgentRequestId, answer.ModelId, _timeProvider.GetUtcNow());
        await _dbContext.SaveChangesAsync(cancellationToken);
        return new ConversationTurnDto(
            conversation.Id,
            conversation.Title,
            answer.ModelId,
            ConversationMessageDto.Visible(asked, []),
            ConversationMessageDto.Visible(answered, answer.Citations));
    }

    private async Task<string?> ContinuingModelIdAsync(Guid userId, Conversation? conversation, CancellationToken cancellationToken)
    {
        var models = await _dbContext.AccessibleLlmModelsAsync(userId, _catalog.Models, cancellationToken);
        return models.Continuing(conversation?.LlmModelId);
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
