using Backend.Application.Agent;
using Backend.Application.Common.Abstractions;
using Backend.Application.Documents;
using Backend.Application.Llm;
using Backend.Domain.Accounts;
using Backend.Domain.Agent;
using Backend.Domain.Common;
using Backend.Domain.Conversations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Backend.Application.Conversations.GetConversation;

/// <summary>
/// Returns a conversation of the current user with the model it continues with, hiding the answers that used documents
/// they can no longer read.
/// </summary>
public sealed class GetConversationHandler : IRequestHandler<GetConversationQuery, Result<ConversationDetailsDto>>
{
    private readonly ICurrentUser _currentUser;

    private readonly IAppDbContext _dbContext;

    private readonly LlmModelCatalogOptions _catalog;

    public GetConversationHandler(ICurrentUser currentUser, IAppDbContext dbContext, IOptions<LlmModelCatalogOptions> catalog)
    {
        _currentUser = currentUser;
        _dbContext = dbContext;
        _catalog = catalog.Value;
    }

    public async Task<Result<ConversationDetailsDto>> Handle(GetConversationQuery request, CancellationToken cancellationToken)
    {
        if (_currentUser is not { UserId: { } userId, TenantId: not null })
        {
            return AccountErrors.SessionInvalid;
        }

        var conversation = await _dbContext.ConversationsOwnedBy(userId).AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == request.Id, cancellationToken);
        if (conversation is null)
        {
            return ConversationErrors.NotFound;
        }

        var messages = await _dbContext.CheckedMessagesOf(userId, request.Id).AsNoTracking().ToListAsync(cancellationToken);
        var citations = await CitationsAsync(userId, messages, cancellationToken);
        var models = await _dbContext.AccessibleLlmModelsAsync(userId, _catalog.Models, cancellationToken);
        return new ConversationDetailsDto(
            ConversationDto.From(conversation),
            models.Continuing(conversation.LlmModelId),
            messages.Select(checkedMessage => Describe(checkedMessage, citations)).ToList());
    }

    private async Task<ILookup<Guid, AgentCitation>> CitationsAsync(
        Guid userId, IReadOnlyList<CheckedMessage> messages, CancellationToken cancellationToken)
    {
        var requestIds = messages
            .Where(checkedMessage => !checkedMessage.Hidden)
            .Select(checkedMessage => checkedMessage.Message.AgentRequestId)
            .OfType<Guid>()
            .ToList();
        var cited = await (
                from document in _dbContext.AgentRequests.SelectMany(agentRequest => agentRequest.Documents)
                join readable in _dbContext.ReadableDocumentsBy(userId) on document.DocumentId equals readable.Document.Id
                where requestIds.Contains(document.AgentRequestId) && document.Access == AgentDocumentAccess.Cited
                select new { document.AgentRequestId, readable.Document.Id, readable.Document.Name })
            .ToListAsync(cancellationToken);
        return cited.ToLookup(citation => citation.AgentRequestId, citation => new AgentCitation(citation.Id, citation.Name));
    }

    private static ConversationMessageDto Describe(CheckedMessage checkedMessage, ILookup<Guid, AgentCitation> citations)
    {
        var message = checkedMessage.Message;
        if (checkedMessage.Hidden)
        {
            return ConversationMessageDto.HiddenAnswer(message);
        }

        var cited = message.AgentRequestId is { } requestId
            ? citations[requestId].OrderBy(citation => message.Content.IndexOf($"[[{citation.DocumentId}]]", StringComparison.Ordinal)).ToList()
            : [];
        return ConversationMessageDto.Visible(message, cited);
    }
}
