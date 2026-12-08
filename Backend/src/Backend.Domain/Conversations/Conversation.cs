namespace Backend.Domain.Conversations;

/// <summary>The questions a user asked the agent and its answers, visible only to that user.</summary>
public sealed class Conversation
{
    public const int TitleMaxLength = 200;

    public const int QuestionMaxLength = 4000;

    private readonly List<ConversationMessage> _messages = [];

    private Conversation()
    {
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public ConversationOwnerType OwnerType { get; private set; }

    public Guid OwnerId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>When the last turn was added.</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>The catalog id of the model that answered the last turn; <see langword="null"/> before the first answer.</summary>
    public string? LlmModelId { get; private set; }

    /// <summary>The messages added since the conversation was loaded.</summary>
    public IReadOnlyList<ConversationMessage> Messages => _messages;

    /// <summary>Starts a conversation of a user with a new identifier, titled after its first question.</summary>
    /// <param name="tenantId">The tenant the conversation belongs to.</param>
    /// <param name="userId">The user who owns the conversation.</param>
    /// <param name="question">The first question; the title is its beginning.</param>
    /// <param name="createdAt">The current time.</param>
    /// <returns>The new conversation, without messages.</returns>
    public static Conversation Start(Guid tenantId, Guid userId, string question, DateTimeOffset createdAt) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            OwnerType = ConversationOwnerType.User,
            OwnerId = userId,
            Title = question.Length > TitleMaxLength ? question[..TitleMaxLength].TrimEnd() : question,
            CreatedAt = createdAt,
            UpdatedAt = createdAt,
        };

    /// <summary>Adds a question and the answer of the agent to it.</summary>
    /// <param name="question">The question of the owner.</param>
    /// <param name="askedAt">When the question was asked.</param>
    /// <param name="answer">The answer of the agent.</param>
    /// <param name="agentRequestId">The request to the agent that produced the answer.</param>
    /// <param name="modelId">The catalog id of the model that answered, which the next turns continue with.</param>
    /// <param name="answeredAt">When the answer was produced.</param>
    /// <returns>The question and the answer added.</returns>
    public (ConversationMessage Question, ConversationMessage Answer) AddTurn(
        string question, DateTimeOffset askedAt, string answer, Guid agentRequestId, string modelId, DateTimeOffset answeredAt)
    {
        var asked = ConversationMessage.Create(this, ConversationMessageRole.User, question, agentRequestId: null, askedAt);
        var answered = ConversationMessage.Create(this, ConversationMessageRole.Assistant, answer, agentRequestId, answeredAt);
        _messages.Add(asked);
        _messages.Add(answered);
        UpdatedAt = answeredAt;
        LlmModelId = modelId;
        return (asked, answered);
    }
}
