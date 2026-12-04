using AwesomeAssertions;
using Backend.Application.Conversations.DeleteConversation;
using Backend.Application.Tests.Collections;
using Backend.Domain.Conversations;
using Backend.Testing;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Application.Tests.Conversations.DeleteConversation;

public sealed class DeleteConversationHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private CollectionCaller Caller => new(_host);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Deletes_the_conversation_and_its_messages()
    {
        var owner = await postgres.CreateTenantAsync();
        var conversation = await postgres.CreateConversationAsync(owner, [new StoredConversations.StoredTurn("Who signed it?", "Anna.", [])]);

        var result = await Caller.SendAsAsync(owner, new DeleteConversationCommand(conversation.Id));

        result.IsSuccess.Should().BeTrue();
        await using var context = postgres.CreateDbContext(owner);
        (await context.Conversations.AnyAsync(TestContext.Current.CancellationToken)).Should().BeFalse();
        (await context.ConversationMessages.AnyAsync(TestContext.Current.CancellationToken)).Should().BeFalse();
    }

    [Fact]
    public async Task Fails_as_not_found_for_a_conversation_of_another_user()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);
        var conversation = await postgres.CreateConversationAsync(owner, [new StoredConversations.StoredTurn("Who signed it?", "Anna.", [])]);

        var result = await Caller.SendAsAsync(member, new DeleteConversationCommand(conversation.Id));

        result.Error.Should().Be(ConversationErrors.NotFound);
        await using var context = postgres.CreateDbContext(owner);
        (await context.Conversations.CountAsync(TestContext.Current.CancellationToken)).Should().Be(1);
    }
}
