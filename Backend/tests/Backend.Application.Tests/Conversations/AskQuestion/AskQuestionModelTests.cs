using AwesomeAssertions;
using Backend.Application.Conversations.AskQuestion;
using Backend.Application.Tests.Collections;
using Backend.Domain.Agent;
using Backend.Testing;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Application.Tests.Conversations.AskQuestion;

public sealed class AskQuestionModelTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const string Question = "How long is the notice period?";

    private readonly ApplicationHost _host = new(postgres);

    private CollectionCaller Caller => new(_host);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task Starts_a_conversation_with_the_chosen_model()
    {
        var owner = await CreateOwnerWithTwoModelsAsync();
        _host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("Ninety days."));

        var result = await Caller.SendAsAsync(owner, new AskQuestionCommand(null, Question, ModelId: TestLlmModels.Advanced));

        result.Turn().ModelId.Should().Be(TestLlmModels.Advanced);
        _host.LlmClient.Requests.Select(request => request.ModelId).Should().Equal(TestLlmModels.Advanced);
    }

    [Fact]
    public async Task Continues_a_conversation_with_its_model_when_none_is_chosen()
    {
        var owner = await CreateOwnerWithTwoModelsAsync();
        _host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("Ninety days."));
        _host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("By registered letter."));
        var started = await Caller.SendAsAsync(owner, new AskQuestionCommand(null, Question, ModelId: TestLlmModels.Advanced));

        var result = await Caller.SendAsAsync(owner, new AskQuestionCommand(started.Turn().ConversationId, "How is it sent?"));

        result.Turn().ModelId.Should().Be(TestLlmModels.Advanced);
        _host.LlmClient.Requests.Select(request => request.ModelId).Should().Equal(TestLlmModels.Advanced, TestLlmModels.Advanced);
    }

    [Fact]
    public async Task Continues_a_conversation_with_the_default_model_once_its_model_is_no_longer_usable()
    {
        var owner = await CreateOwnerWithTwoModelsAsync();
        _host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("Ninety days."));
        _host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("By registered letter."));
        var started = await Caller.SendAsAsync(owner, new AskQuestionCommand(null, Question, ModelId: TestLlmModels.Advanced));
        await EnableAsync(owner, [TestLlmModels.Fast], TestLlmModels.Fast);

        var result = await Caller.SendAsAsync(owner, new AskQuestionCommand(started.Turn().ConversationId, "How is it sent?"));

        result.Turn().ModelId.Should().Be(TestLlmModels.Fast);
    }

    [Fact]
    public async Task Fails_when_the_chosen_model_is_not_usable()
    {
        var owner = await CreateOwnerWithTwoModelsAsync();

        var result = await Caller.SendAsAsync(owner, new AskQuestionCommand(null, Question, ModelId: TestLlmModels.OpenAI));

        result.Error.Should().Be(AgentErrors.ModelUnavailable);
        _host.LlmClient.Requests.Should().BeEmpty();
    }

    private async Task<TestUser> CreateOwnerWithTwoModelsAsync()
    {
        var owner = await postgres.CreateTenantAsync();
        await AgentHost.ConfigureModelAsync(postgres, owner);
        await EnableAsync(owner, [TestLlmModels.Fast, TestLlmModels.Advanced], TestLlmModels.Fast);
        return owner;
    }

    private async Task EnableAsync(TestUser owner, IReadOnlyCollection<string> enabledModelIds, string defaultModelId)
    {
        await using var context = postgres.CreateDbContext(owner);
        (await context.Tenants.SingleAsync(TestContext.Current.CancellationToken)).ChangeLlmModels(enabledModelIds, defaultModelId);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
}
