using AwesomeAssertions;
using Backend.Application.Agent;
using Backend.Domain.Agent;
using Backend.Domain.Llm;
using Backend.Testing;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Agent.Tests;

public sealed class AgentModelChoiceTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const string Question = "How long is the notice period?";

    private readonly List<AgentHost> _hosts = [];

    public async ValueTask DisposeAsync()
    {
        foreach (var host in _hosts)
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task Answers_with_the_chosen_model()
    {
        var host = await CreateHostWithTwoModelsAsync();
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("Ninety days."));

        var result = await host.AskForOutcomeAsync(Question, modelId: TestLlmModels.Advanced);

        result.Value.Should().BeOfType<AgentOutcome.Answered>().Which.Answer.ModelId.Should().Be(TestLlmModels.Advanced);
        host.LlmClient.Requests.Select(request => request.ModelId).Should().Equal(TestLlmModels.Advanced);
    }

    [Fact]
    public async Task Answers_with_the_default_model_when_none_is_chosen()
    {
        var host = await CreateHostWithTwoModelsAsync();
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("Ninety days."));

        var result = await host.AskAsync(Question);

        result.Value.ModelId.Should().Be(TestLlmModels.Fast);
        host.LlmClient.Requests.Select(request => request.ModelId).Should().Equal(TestLlmModels.Fast);
    }

    [Theory]
    [InlineData(TestLlmModels.OpenAI)]
    [InlineData("not-in-the-catalog")]
    public async Task Refuses_a_chosen_model_that_is_not_usable(string modelId)
    {
        var host = await CreateHostWithTwoModelsAsync();

        var result = await host.AskForOutcomeAsync(Question, modelId: modelId);

        result.Error.Should().Be(AgentErrors.ModelUnavailable);
        host.LlmClient.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Answers_a_restricted_member_with_their_first_allowed_model()
    {
        var (owner, member, host) = await CreateMemberHostWithTwoModelsAsync();
        await postgres.SetMemberLlmAccessAsync(owner, member.Id, access => access.ChangeModels(false, [], [LlmModelCategory.Advanced], []));
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("Ninety days."));

        var result = await host.AskAsync(Question);

        result.Value.ModelId.Should().Be(TestLlmModels.Advanced);
    }

    [Fact]
    public async Task Refuses_a_chosen_model_the_member_cannot_use()
    {
        var (owner, member, host) = await CreateMemberHostWithTwoModelsAsync();
        await postgres.SetMemberLlmAccessAsync(owner, member.Id, access => access.ChangeModels(false, [], [LlmModelCategory.Fast], []));

        var result = await host.AskForOutcomeAsync(Question, modelId: TestLlmModels.Advanced);

        result.Error.Should().Be(AgentErrors.ModelUnavailable);
        host.LlmClient.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Refuses_a_member_who_can_use_no_model()
    {
        var (owner, member, host) = await CreateMemberHostWithTwoModelsAsync();
        await postgres.SetMemberLlmAccessAsync(owner, member.Id, access => access.ChangeModels(false, [LlmProvider.OpenAI], [], []));

        var result = await host.AskForOutcomeAsync(Question);

        result.Error.Should().Be(AgentErrors.NoModelAccess);
        host.LlmClient.Requests.Should().BeEmpty();
    }

    private async Task<(TestUser Owner, TestUser Member, AgentHost Host)> CreateMemberHostWithTwoModelsAsync()
    {
        var owner = await CreateTenantWithTwoModelsAsync();
        var member = await postgres.CreateMemberAsync(owner);
        var host = new AgentHost(postgres, member, new FakeEmbeddingProvider());
        _hosts.Add(host);
        return (owner, member, host);
    }

    private async Task<TestUser> CreateTenantWithTwoModelsAsync()
    {
        var owner = await postgres.CreateTenantAsync();
        await AgentHost.ConfigureModelAsync(postgres, owner);
        await using (var context = postgres.CreateDbContext(owner))
        {
            (await context.Tenants.SingleAsync(TestContext.Current.CancellationToken))
                .ChangeLlmModels([TestLlmModels.Fast, TestLlmModels.Advanced], TestLlmModels.Fast);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        return owner;
    }

    private async Task<AgentHost> CreateHostWithTwoModelsAsync()
    {
        var owner = await CreateTenantWithTwoModelsAsync();
        var host = new AgentHost(postgres, owner, new FakeEmbeddingProvider());
        _hosts.Add(host);
        return host;
    }
}
