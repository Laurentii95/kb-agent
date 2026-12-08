using AwesomeAssertions;
using Backend.Agent.Tools;
using Backend.Application.Agent;
using Backend.Domain.Agent;
using Backend.Domain.Collections;
using Backend.Domain.Documents;
using Backend.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using Xunit;

namespace Backend.Agent.Tests;

public sealed class AgentBudgetTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const string Question = "How long is the notice period?";

    private const string Passage = "The notice period is ninety days";

    private const string FlagTool = "flagExpensiveRequest";

    private static readonly Dictionary<string, string?> SmallSoftBudget = new() { ["Agent:SoftTokenBudget"] = "5000" };

    private readonly FakeEmbeddingProvider _embeddings = new();

    private readonly List<AgentHost> _hosts = [];

    public async ValueTask DisposeAsync()
    {
        foreach (var host in _hosts)
        {
            await host.DisposeAsync();
        }
    }

    [Fact]
    public async Task Pauses_before_a_step_that_would_exceed_the_token_budget()
    {
        var (owner, _, _) = await CreateTenantWithDocumentAsync();
        var host = CreateHost(owner, SmallSoftBudget);
        EnqueueSearch(host);

        var result = await host.AskForOutcomeAsync(Question);

        var confirmation = ConfirmationOf(result.Value);
        confirmation.Should().BeEquivalentTo(new { Reason = AgentConfirmationReason.TokenBudgetReached, SpentCostUsd = 0.0015m });
        confirmation.EstimatedCostUsd.Should().BeGreaterThan(confirmation.SpentCostUsd);
        host.LlmClient.Requests.Should().ContainSingle();
        (await ReadRequestAsync(owner, confirmation.AgentRequestId)).Should().BeEquivalentTo(new
        {
            Status = AgentRequestStatus.AwaitingConfirmation,
            Steps = new[] { new { Ordinal = 0 } },
        });
    }

    [Fact]
    public async Task Resumes_a_confirmed_request_where_it_paused()
    {
        var (owner, document, _) = await CreateTenantWithDocumentAsync();
        var host = CreateHost(owner, SmallSoftBudget);
        EnqueueSearch(host);
        var paused = ConfirmationOf((await host.AskForOutcomeAsync(Question)).Value);
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text($"Ninety days [[{document.Id}]]."));

        var result = await host.AskForOutcomeAsync(Question, confirmedAgentRequestId: paused.AgentRequestId);

        result.Value.Should().BeOfType<AgentOutcome.Answered>().Which.Answer.Should().BeEquivalentTo(new
        {
            AgentRequestId = paused.AgentRequestId,
            Citations = new[] { new AgentCitation(document.Id, document.Name) },
        });
        var resumed = host.LlmClient.Requests[1];
        resumed.Messages.Take(2).Should().Equal(host.LlmClient.Requests[0].Messages, SameMessage);
        FakeLlmClient.ToolResults(resumed.Messages).Should().ContainSingle().Which.Should().Contain(Passage);
        resumed.Options.ToolMode.Should().Be(ChatToolMode.Auto);
        (await ReadRequestAsync(owner, paused.AgentRequestId)).Should().BeEquivalentTo(new
        {
            Status = AgentRequestStatus.Completed,
            Steps = new[] { new { Ordinal = 0 }, new { Ordinal = 1 } },
        });
        (await CheckpointCountAsync(owner)).Should().Be(0);
    }

    [Fact]
    public async Task Answers_without_tools_once_the_next_step_would_exceed_the_whole_budget()
    {
        var (owner, _, _) = await CreateTenantWithDocumentAsync();
        var host = CreateHost(owner, new Dictionary<string, string?> { ["Agent:SoftTokenBudget"] = "5000", ["Agent:MaxTokenBudget"] = "6000" });
        EnqueueSearch(host);
        var paused = ConfirmationOf((await host.AskForOutcomeAsync(Question)).Value);
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("Ninety days."));

        await host.AskForOutcomeAsync(Question, confirmedAgentRequestId: paused.AgentRequestId);

        host.LlmClient.Requests[1].Options.ToolMode.Should().Be(ChatToolMode.None);
    }

    [Fact]
    public async Task Pauses_a_request_the_model_flags_as_expensive_before_it_searches()
    {
        var (owner, _, _) = await CreateTenantWithDocumentAsync();
        var host = CreateHost(owner);
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.ToolCall(FlagTool, "{}", Usage()));

        var result = await host.AskForOutcomeAsync("Summarize all the documents.");

        ConfirmationOf(result.Value).Reason.Should().Be(AgentConfirmationReason.ExpensiveRequest);
        host.LlmClient.Requests.Should().ContainSingle();
    }

    [Fact]
    public async Task Tells_the_model_the_user_confirmed_a_flagged_request()
    {
        var (owner, _, _) = await CreateTenantWithDocumentAsync();
        var host = CreateHost(owner);
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.ToolCall(FlagTool, "{}", Usage()));
        var paused = ConfirmationOf((await host.AskForOutcomeAsync("Summarize all the documents.")).Value);
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("A summary."));

        var result = await host.AskForOutcomeAsync("Summarize all the documents.", confirmedAgentRequestId: paused.AgentRequestId);

        result.Value.Should().BeOfType<AgentOutcome.Answered>();
        FakeLlmClient.ToolResults(host.LlmClient.Requests[1].Messages).Should().Equal("""{"confirmed":true}""");
    }

    [Fact]
    public async Task Starts_over_confirmed_when_the_question_changed()
    {
        var (owner, _, _) = await CreateTenantWithDocumentAsync();
        var host = CreateHost(owner, SmallSoftBudget);
        EnqueueSearch(host);
        var paused = ConfirmationOf((await host.AskForOutcomeAsync(Question)).Value);
        EnqueueSearch(host);
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("Anna."));

        var result = await host.AskForOutcomeAsync("Who signed it?", confirmedAgentRequestId: paused.AgentRequestId);

        var answer = result.Value.Should().BeOfType<AgentOutcome.Answered>().Which.Answer;
        answer.AgentRequestId.Should().NotBe(paused.AgentRequestId);
        host.LlmClient.Requests[1].Messages.Select(message => message.Text).Should().Equal(AgentPromptText(host), "Who signed it?");
        (await ReadRequestAsync(owner, paused.AgentRequestId)).Should().BeEquivalentTo(new { Status = AgentRequestStatus.Abandoned });
    }

    [Fact]
    public async Task Starts_over_without_the_paused_results_when_a_retrieved_document_is_no_longer_readable()
    {
        var (owner, _, collection) = await CreateTenantWithDocumentAsync();
        var host = CreateHost(owner, SmallSoftBudget);
        EnqueueSearch(host);
        var paused = ConfirmationOf((await host.AskForOutcomeAsync(Question)).Value);
        await RevokeGrantsAsync(owner, collection);
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("I could not find it."));

        var result = await host.AskForOutcomeAsync(Question, confirmedAgentRequestId: paused.AgentRequestId);

        result.Value.Should().BeOfType<AgentOutcome.Answered>().Which.Answer.AgentRequestId.Should().NotBe(paused.AgentRequestId);
        host.LlmClient.Requests[1].Messages.Select(message => message.Text).Should().NotContain(text => text.Contains(Passage));
        FakeLlmClient.ToolResults(host.LlmClient.Requests[1].Messages).Should().BeEmpty();
        (await CheckpointCountAsync(owner)).Should().Be(0);
    }

    [Fact]
    public async Task Refuses_to_resume_a_request_that_is_not_a_paused_request_of_the_user()
    {
        var (owner, _, _) = await CreateTenantWithDocumentAsync();
        var member = await postgres.CreateMemberAsync(owner);
        var host = CreateHost(owner, SmallSoftBudget);
        EnqueueSearch(host);
        var paused = ConfirmationOf((await host.AskForOutcomeAsync(Question)).Value);
        var memberHost = CreateHost(member);

        var otherUser = await memberHost.AskForOutcomeAsync(Question, confirmedAgentRequestId: paused.AgentRequestId);
        var unknown = await host.AskForOutcomeAsync(Question, confirmedAgentRequestId: Guid.CreateVersion7());

        otherUser.Error.Should().Be(AgentErrors.ConfirmationNotFound);
        unknown.Error.Should().Be(AgentErrors.ConfirmationNotFound);
        memberHost.LlmClient.Requests.Should().BeEmpty();
        (await CheckpointCountAsync(owner)).Should().Be(1);
    }

    [Fact]
    public async Task Fails_at_startup_when_the_soft_budget_exceeds_the_whole_budget()
    {
        var owner = await postgres.CreateTenantAsync();
        var host = CreateHost(owner, new Dictionary<string, string?> { ["Agent:SoftTokenBudget"] = "7000", ["Agent:MaxTokenBudget"] = "6000" });

        var ask = () => host.AskForOutcomeAsync(Question);

        await ask.Should().ThrowAsync<OptionsValidationException>();
    }

    private static UsageDetails Usage() => new() { InputTokenCount = 1000, OutputTokenCount = 100 };

    private static void EnqueueSearch(AgentHost host) =>
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.ToolCall(SearchDocumentsTool.Name, $$"""{"query":"{{Passage}}"}""", Usage()));

    private static AgentConfirmation ConfirmationOf(AgentOutcome outcome) =>
        outcome is AgentOutcome.ConfirmationRequired paused
            ? paused.Confirmation
            : throw new InvalidOperationException("The agent did not pause.");

    private static bool SameMessage(ChatMessage actual, ChatMessage expected) => actual.Role == expected.Role && actual.Text == expected.Text;

    private static string AgentPromptText(AgentHost host) => host.LlmClient.Requests[0].Messages[0].Text;

    private AgentHost CreateHost(TestUser user, IReadOnlyDictionary<string, string?>? settings = null)
    {
        var host = new AgentHost(postgres, user, _embeddings, settings: settings);
        _hosts.Add(host);
        return host;
    }

    private async Task<(TestUser Owner, Document Document, Collection Collection)> CreateTenantWithDocumentAsync()
    {
        var owner = await postgres.CreateTenantAsync();
        await AgentHost.ConfigureModelAsync(postgres, owner);
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Viewer)]);
        return (owner, await postgres.CreateSearchableDocumentAsync(owner, collection, _embeddings, [Passage]), collection);
    }

    private async Task RevokeGrantsAsync(TestUser owner, Collection collection)
    {
        await using var context = postgres.CreateDbContext(owner);
        await context.CollectionGrants.Where(grant => grant.CollectionId == collection.Id)
            .ExecuteDeleteAsync(TestContext.Current.CancellationToken);
    }

    private async Task<AgentRequest?> ReadRequestAsync(TestUser user, Guid requestId)
    {
        await using var context = postgres.CreateDbContext(user);
        return await context.AgentRequests.AsNoTracking()
            .Include(request => request.Steps.OrderBy(step => step.Ordinal))
            .SingleOrDefaultAsync(request => request.Id == requestId, TestContext.Current.CancellationToken);
    }

    private async Task<int> CheckpointCountAsync(TestUser user)
    {
        await using var context = postgres.CreateDbContext(user);
        return await context.AgentRequestCheckpoints.CountAsync(TestContext.Current.CancellationToken);
    }
}
