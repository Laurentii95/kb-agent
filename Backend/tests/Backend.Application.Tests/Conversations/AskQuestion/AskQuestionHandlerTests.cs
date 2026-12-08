using AwesomeAssertions;
using Backend.Application.Agent;
using Backend.Application.Common.Paging;
using Backend.Application.Conversations.AskQuestion;
using Backend.Application.Conversations.SearchConversations;
using Backend.Application.Tests.Collections;
using Backend.Domain.Agent;
using Backend.Domain.Collections;
using Backend.Domain.Common;
using Backend.Domain.Conversations;
using Backend.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Xunit;

namespace Backend.Application.Tests.Conversations.AskQuestion;

public sealed class AskQuestionHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const string Question = "How long is the notice period?";

    private readonly ApplicationHost _host = new(postgres);

    private CollectionCaller Caller => new(_host);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Starts_a_conversation_titled_after_the_question_and_stores_the_turn()
    {
        var owner = await CreateOwnerAsync();
        _host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("Ninety days."));

        var result = await Caller.SendAsAsync(owner, new AskQuestionCommand(null, $"  {Question}  "));

        result.Turn().Should().BeEquivalentTo(new
        {
            Title = Question,
            Question = new { Role = ConversationMessageRole.User, Content = Question, Hidden = false },
            Answer = new { Role = ConversationMessageRole.Assistant, Content = "Ninety days.", Hidden = false },
        });
        (await StoredMessagesAsync(owner, result.Turn().ConversationId)).Should().Equal(
            (ConversationMessageRole.User, Question, false),
            (ConversationMessageRole.Assistant, "Ninety days.", true));
    }

    [Fact]
    public async Task Stores_the_model_that_answered_in_the_conversation()
    {
        var owner = await CreateOwnerAsync();
        _host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("Ninety days."));

        var result = await Caller.SendAsAsync(owner, new AskQuestionCommand(null, Question));

        (await StoredConversationAsync(owner, result.Turn().ConversationId)).LlmModelId.Should().Be(TestLlmModels.Fast);
    }

    [Fact]
    public async Task Titles_a_conversation_with_the_beginning_of_a_long_question()
    {
        var owner = await CreateOwnerAsync();
        _host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("Ninety days."));

        var result = await Caller.SendAsAsync(owner, new AskQuestionCommand(null, new string('q', Conversation.TitleMaxLength + 50)));

        result.Turn().Title.Should().Be(new string('q', Conversation.TitleMaxLength));
    }

    [Fact]
    public async Task Continues_a_conversation_with_the_turns_its_owner_may_still_see()
    {
        var owner = await CreateOwnerAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Viewer)]);
        var readable = await postgres.CreateSearchableDocumentAsync(owner, collection, new FakeEmbeddingProvider(), ["Ninety days"]);
        var conversation = await postgres.CreateConversationAsync(owner, [
            new StoredConversations.StoredTurn("Who signed it?", "Anna.", [readable.Id]),
            new StoredConversations.StoredTurn("What is her salary?", "Secret.", [Guid.CreateVersion7()]),
        ]);
        _host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("Ninety days."));

        var result = await Caller.SendAsAsync(owner, new AskQuestionCommand(conversation.Id, Question));

        result.Turn().ConversationId.Should().Be(conversation.Id);
        _host.LlmClient.Requests[0].Messages.Skip(1).Select(message => (message.Role, message.Text)).Should().Equal(
            (ChatRole.User, "Who signed it?"), (ChatRole.Assistant, "Anna."), (ChatRole.User, Question));
        (await StoredMessagesAsync(owner, conversation.Id)).Should().HaveCount(6);
    }

    [Fact]
    public async Task Stores_nothing_when_the_agent_cannot_answer()
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(owner, new AskQuestionCommand(null, Question));

        result.Error.Should().Be(AgentErrors.ModelUnavailable);
        (await Caller.SendAsAsync(owner, new SearchConversationsQuery(null, new PageRequest(0, 10)))).Value.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task Stores_nothing_while_the_agent_waits_for_the_confirmation_of_the_cost()
    {
        var owner = await CreateOwnerAsync();
        _host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.ToolCall("flagExpensiveRequest", "{}"));

        var result = await Caller.SendAsAsync(owner, new AskQuestionCommand(null, Question));

        result.Value.Should().BeOfType<AskQuestionOutcome.ConfirmationRequired>()
            .Which.Confirmation.Reason.Should().Be(AgentConfirmationReason.ExpensiveRequest);
        (await Caller.SendAsAsync(owner, new SearchConversationsQuery(null, new PageRequest(0, 10)))).Value.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task Stores_the_turn_once_the_confirmed_request_answers()
    {
        var owner = await CreateOwnerAsync();
        _host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.ToolCall("flagExpensiveRequest", "{}"));
        _host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("Ninety days."));
        var paused = await Caller.SendAsAsync(owner, new AskQuestionCommand(null, Question));
        var agentRequestId = paused.Value.Should().BeOfType<AskQuestionOutcome.ConfirmationRequired>().Which.Confirmation.AgentRequestId;

        var result = await Caller.SendAsAsync(owner, new AskQuestionCommand(null, Question, agentRequestId));

        (await StoredMessagesAsync(owner, result.Turn().ConversationId)).Should().Equal(
            (ConversationMessageRole.User, Question, false),
            (ConversationMessageRole.Assistant, "Ninety days.", true));
    }

    [Fact]
    public async Task Fails_as_not_found_for_a_conversation_of_another_user()
    {
        var owner = await CreateOwnerAsync();
        var member = await postgres.CreateMemberAsync(owner);
        var conversation = await postgres.CreateConversationAsync(owner, [new StoredConversations.StoredTurn("Who signed it?", "Anna.", [])]);

        var result = await Caller.SendAsAsync(member, new AskQuestionCommand(conversation.Id, Question));

        result.Error.Should().Be(ConversationErrors.NotFound);
        _host.LlmClient.Requests.Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Fails_when_the_question_is_blank_or_too_long(string? question)
    {
        var owner = await CreateOwnerAsync();

        var result = await Caller.SendAsAsync(
            owner, new AskQuestionCommand(null, question ?? new string('q', Conversation.QuestionMaxLength + 1)));

        result.Error.Fields.Should().Equal(
            new FieldError(nameof(AskQuestionCommand.Question), ConversationErrors.QuestionInvalidCode));
        _host.LlmClient.Requests.Should().BeEmpty();
    }

    private async Task<TestUser> CreateOwnerAsync()
    {
        var owner = await postgres.CreateTenantAsync();
        await AgentHost.ConfigureModelAsync(postgres, owner);
        return owner;
    }

    private async Task<Conversation> StoredConversationAsync(TestUser owner, Guid conversationId)
    {
        await using var context = postgres.CreateDbContext(owner);
        return await context.Conversations.AsNoTracking()
            .SingleAsync(conversation => conversation.Id == conversationId, TestContext.Current.CancellationToken);
    }

    private async Task<List<(ConversationMessageRole Role, string Content, bool HasRequest)>> StoredMessagesAsync(
        TestUser owner, Guid conversationId)
    {
        await using var context = postgres.CreateDbContext(owner);
        var messages = await context.ConversationMessages
            .Where(message => message.ConversationId == conversationId)
            .OrderBy(message => message.CreatedAt).ThenBy(message => message.Role)
            .ToListAsync(TestContext.Current.CancellationToken);
        return messages.Select(message => (message.Role, message.Content, message.AgentRequestId is not null)).ToList();
    }
}
