using AwesomeAssertions;
using Backend.Application.Agent;
using Backend.Application.Conversations.GetConversation;
using Backend.Application.Tests.Collections;
using Backend.Domain.Collections;
using Backend.Domain.Conversations;
using Backend.Domain.Documents;
using Backend.Testing;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Application.Tests.Conversations.GetConversation;

public sealed class GetConversationHandlerTests(PostgresFixture postgres) : IAsyncDisposable
{
    private readonly ApplicationHost _host = new(postgres);

    private CollectionCaller Caller => new(_host);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Returns_the_messages_with_the_citations_of_the_answers()
    {
        var (owner, document) = await CreateOwnerWithDocumentAsync();
        var conversation = await CreateConversationAsync(owner, document);

        var result = await Caller.SendAsAsync(owner, new GetConversationQuery(conversation.Id));

        result.Value.Should().BeEquivalentTo(new
        {
            Conversation = new { conversation.Id, Title = "Who signed it?" },
            Messages = new[]
            {
                new { Role = ConversationMessageRole.User, Content = (string?)"Who signed it?", Hidden = false, Citations = Array.Empty<AgentCitation>() },
                new
                {
                    Role = ConversationMessageRole.Assistant,
                    Content = (string?)$"Anna [[{document.Id}]].",
                    Hidden = false,
                    Citations = new[] { new AgentCitation(document.Id, document.Name) },
                },
            },
        });
    }

    [Theory]
    [InlineData(new[] { TestLlmModels.Fast, TestLlmModels.Advanced }, TestLlmModels.Fast)]
    [InlineData(new[] { TestLlmModels.Advanced }, TestLlmModels.Advanced)]
    public async Task Returns_the_model_of_the_conversation_while_usable_or_else_the_default_model(
        string[] enabledModelIds, string expectedModelId)
    {
        var (owner, document) = await CreateOwnerWithDocumentAsync();
        var conversation = await CreateConversationAsync(owner, document);
        await AgentHost.ConfigureModelAsync(postgres, owner, TestLlmModels.Advanced);
        await using (var context = postgres.CreateDbContext(owner))
        {
            (await context.Tenants.SingleAsync(TestContext.Current.CancellationToken)).ChangeLlmModels(enabledModelIds, TestLlmModels.Advanced);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var result = await Caller.SendAsAsync(owner, new GetConversationQuery(conversation.Id));

        result.Value.ModelId.Should().Be(expectedModelId);
    }

    [Fact]
    public async Task Returns_no_model_when_the_tenant_has_no_usable_model()
    {
        var (owner, document) = await CreateOwnerWithDocumentAsync();
        var conversation = await CreateConversationAsync(owner, document);

        var result = await Caller.SendAsAsync(owner, new GetConversationQuery(conversation.Id));

        result.Value.ModelId.Should().BeNull();
    }

    [Fact]
    public async Task Hides_an_answer_that_used_a_deleted_document_but_not_its_question()
    {
        var (owner, document) = await CreateOwnerWithDocumentAsync();
        var conversation = await CreateConversationAsync(owner, document);
        await using (var context = postgres.CreateDbContext(owner))
        {
            await context.Documents.Where(candidate => candidate.Id == document.Id).ExecuteDeleteAsync(TestContext.Current.CancellationToken);
        }

        var result = await Caller.SendAsAsync(owner, new GetConversationQuery(conversation.Id));

        result.Value.Messages.Should().BeEquivalentTo(new[]
        {
            new { Content = (string?)"Who signed it?", Hidden = false },
            new { Content = (string?)null, Hidden = true },
        });
        result.Value.Messages[1].Citations.Should().BeEmpty();
    }

    [Fact]
    public async Task Shows_a_hidden_answer_again_once_its_documents_are_readable()
    {
        var (owner, document) = await CreateOwnerWithDocumentAsync();
        var conversation = await CreateConversationAsync(owner, document);

        await postgres.SetDocumentStatusAsync(document, DocumentStatus.Failed);
        var hidden = await Caller.SendAsAsync(owner, new GetConversationQuery(conversation.Id));
        await postgres.SetDocumentStatusAsync(document, DocumentStatus.Ready);
        var visible = await Caller.SendAsAsync(owner, new GetConversationQuery(conversation.Id));

        hidden.Value.Messages[1].Hidden.Should().BeTrue();
        visible.Value.Messages[1].Should().BeEquivalentTo(new { Content = (string?)$"Anna [[{document.Id}]].", Hidden = false });
    }

    [Fact]
    public async Task Hides_an_answer_whose_request_to_the_agent_no_longer_exists()
    {
        var (owner, document) = await CreateOwnerWithDocumentAsync();
        var conversation = await CreateConversationAsync(owner, document);
        await using (var context = postgres.CreateDbContext(owner))
        {
            await context.AgentRequests.ExecuteDeleteAsync(TestContext.Current.CancellationToken);
        }

        var result = await Caller.SendAsAsync(owner, new GetConversationQuery(conversation.Id));

        result.Value.Messages[1].Should().BeEquivalentTo(new { Content = (string?)null, Hidden = true });
    }

    [Fact]
    public async Task Fails_as_not_found_for_a_conversation_of_another_user()
    {
        var (owner, document) = await CreateOwnerWithDocumentAsync();
        var member = await postgres.CreateMemberAsync(owner);
        var conversation = await CreateConversationAsync(owner, document);

        var result = await Caller.SendAsAsync(member, new GetConversationQuery(conversation.Id));

        result.Error.Should().Be(ConversationErrors.NotFound);
    }

    private async Task<(TestUser Owner, Document Document)> CreateOwnerWithDocumentAsync()
    {
        var owner = await postgres.CreateTenantAsync();
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Viewer)]);
        return (owner, await postgres.CreateSearchableDocumentAsync(owner, collection, new FakeEmbeddingProvider(), ["Signed by Anna"]));
    }

    private Task<Conversation> CreateConversationAsync(TestUser owner, Document document) =>
        postgres.CreateConversationAsync(owner, [
            new StoredConversations.StoredTurn("Who signed it?", $"Anna [[{document.Id}]].", [document.Id], [document.Id]),
        ]);
}
