using AwesomeAssertions;
using Backend.Application.Common.Paging;
using Backend.Application.Conversations;
using Backend.Application.Conversations.AskQuestion;
using Backend.Application.Conversations.SearchConversations;
using Backend.Application.Tests.Collections;
using Backend.Domain.Common;
using Backend.Testing;
using Xunit;

namespace Backend.Application.Tests.Conversations.SearchConversations;

public sealed class SearchConversationsHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private CollectionCaller Caller => new(_host);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Returns_the_conversations_of_the_caller_most_recently_updated_first()
    {
        var owner = await postgres.CreateTenantAsync();
        await AgentHost.ConfigureModelAsync(postgres, owner);
        var member = await postgres.CreateMemberAsync(owner);
        await postgres.CreateConversationAsync(member, [new StoredConversations.StoredTurn("Not mine", "No.", [])]);
        foreach (var question in new[] { "First contract", "Second contract", "Invoices" })
        {
            _host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("Answer."));
            await Caller.SendAsAsync(owner, new AskQuestionCommand(null, question));
        }

        var result = await Caller.SendAsAsync(owner, new SearchConversationsQuery("CONTRACT", new PageRequest(0, 10)));

        result.Value.Items.Select(conversation => conversation.Title).Should().Equal("Second contract", "First contract");
        result.Value.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task Fails_when_the_sort_is_unknown()
    {
        var owner = await postgres.CreateTenantAsync();

        var result = await Caller.SendAsAsync(
            owner, new SearchConversationsQuery(null, new PageRequest(0, 10), (ConversationSort)99));

        result.Error.Fields.Should().Equal(new FieldError(nameof(SearchConversationsQuery.Sort), CommonErrors.SortInvalidCode));
    }
}
