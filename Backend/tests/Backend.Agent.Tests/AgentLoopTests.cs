using AwesomeAssertions;
using Backend.Agent.Tools;
using Backend.Application.Agent;
using Backend.Domain.Agent;
using Backend.Domain.Collections;
using Backend.Domain.Documents;
using Backend.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Xunit;

namespace Backend.Agent.Tests;

public sealed class AgentLoopTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const string Question = "How long is the notice period?";

    private const string Passage = "The notice period is ninety days";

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
    public async Task Answers_with_the_citations_of_the_documents_the_tools_returned()
    {
        var (owner, document) = await CreateTenantWithDocumentAsync();
        var host = CreateHost(owner);
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.ToolCall(SearchDocumentsTool.Name, $$"""{"query":"{{Passage}}"}"""));
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text($"Ninety days [[{document.Id}]]."));

        var result = await host.AskAsync(Question);

        result.Value.Should().BeEquivalentTo(new
        {
            Text = $"Ninety days [[{document.Id}]].",
            Citations = new[] { new AgentCitation(document.Id, document.Name) },
        });
        (await ReadRequestAsync(owner, result.Value.AgentRequestId)).Should().BeEquivalentTo(new
        {
            Status = AgentRequestStatus.Completed,
            ActorId = owner.Id,
            ModelId = TestLlmModels.Fast,
            Documents = new[]
            {
                new { DocumentId = document.Id, Access = AgentDocumentAccess.Retrieved },
                new { DocumentId = document.Id, Access = AgentDocumentAccess.Cited },
            },
        });
    }

    [Fact]
    public async Task Removes_the_citations_of_documents_the_tools_did_not_return()
    {
        var (owner, document) = await CreateTenantWithDocumentAsync();
        var host = CreateHost(owner);
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text($"Ninety days [[{document.Id}]] [[{Guid.CreateVersion7()}]] [[not-an-id]]."));

        var result = await host.AskAsync(Question);

        result.Value.Should().BeEquivalentTo(new { Text = "Ninety days   .", Citations = Array.Empty<AgentCitation>() });
        (await ReadRequestAsync(owner, result.Value.AgentRequestId)).Should()
            .BeEquivalentTo(new { Documents = Array.Empty<AgentRequestDocument>() });
    }

    [Fact]
    public async Task Sends_the_question_the_tool_results_and_the_same_instructions_and_tools_on_every_step()
    {
        var (owner, _) = await CreateTenantWithDocumentAsync();
        var host = CreateHost(owner);
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.ToolCall(SearchDocumentsTool.Name, $$"""{"query":"{{Passage}}"}"""));
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("Ninety days."));

        await host.AskAsync(Question);

        var (first, second) = (host.LlmClient.Requests[0], host.LlmClient.Requests[1]);
        first.Messages.Select(message => message.Role).Should().Equal(ChatRole.System, ChatRole.User);
        first.Messages[1].Text.Should().Be(Question);
        FakeLlmClient.ToolResults(second.Messages).Should().ContainSingle().Which.Should().Contain(Passage);
        second.Messages.Take(2).Should().Equal(first.Messages);
        first.Options.Should().BeEquivalentTo(new { ToolMode = ChatToolMode.Auto, MaxOutputTokens = 4096 });
        first.Options.Tools?.Select(tool => tool.Name).Should()
            .Equal(SearchDocumentsTool.Name, ReadDocumentTool.Name, ListDocumentsTool.Name, "flagExpensiveRequest");
        second.Options.Should().BeSameAs(first.Options);
    }

    [Fact]
    public async Task Sends_the_earlier_turns_of_the_conversation_before_the_question()
    {
        var (owner, _) = await CreateTenantWithDocumentAsync();
        var host = CreateHost(owner);
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("Ninety days."));

        await host.AskAsync(Question, [new ConversationTurn("Who signed it?", "Anna."), new ConversationTurn("When?", "In May.")]);

        host.LlmClient.Requests[0].Messages.Select(message => (message.Role, message.Text)).Skip(1).Should().Equal(
            (ChatRole.User, "Who signed it?"),
            (ChatRole.Assistant, "Anna."),
            (ChatRole.User, "When?"),
            (ChatRole.Assistant, "In May."),
            (ChatRole.User, Question));
    }

    [Fact]
    public async Task Sends_only_the_most_recent_turns_of_the_conversation()
    {
        var (owner, _) = await CreateTenantWithDocumentAsync();
        var host = CreateHost(owner, new Dictionary<string, string?> { ["Agent:MaxHistoryTurns"] = "1" });
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("Ninety days."));

        await host.AskAsync(Question, [new ConversationTurn("Who signed it?", "Anna."), new ConversationTurn("When?", "In May.")]);

        host.LlmClient.Requests[0].Messages.Select(message => message.Text).Skip(1).Should().Equal("When?", "In May.", Question);
    }

    [Fact]
    public async Task Forbids_tools_at_the_last_step_so_the_model_answers()
    {
        var (owner, _) = await CreateTenantWithDocumentAsync();
        var host = CreateHost(owner, new Dictionary<string, string?> { ["Agent:MaxSteps"] = "2" });
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.ToolCall(SearchDocumentsTool.Name, $$"""{"query":"{{Passage}}"}"""));
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.ToolCall(SearchDocumentsTool.Name, """{"query":"notice"}"""));

        var result = await host.AskAsync(Question);

        result.IsSuccess.Should().BeTrue();
        host.LlmClient.Requests.Select(request => request.Options.ToolMode).Should().Equal(ChatToolMode.Auto, ChatToolMode.None);
    }

    [Fact]
    public async Task Records_the_tokens_of_every_step()
    {
        var (owner, _) = await CreateTenantWithDocumentAsync();
        var host = CreateHost(owner);
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.ToolCall(
            SearchDocumentsTool.Name, $$"""{"query":"{{Passage}}"}""",
            new UsageDetails { InputTokenCount = 1200, OutputTokenCount = 30, AdditionalCounts = new() { ["cache_write_input_tokens"] = 1000 } }));
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text(
            "Ninety days.", new UsageDetails { InputTokenCount = 1500, OutputTokenCount = 10, CachedInputTokenCount = 1000 }));

        var result = await host.AskAsync(Question);

        (await ReadRequestAsync(owner, result.Value.AgentRequestId)).Should().BeEquivalentTo(new
        {
            Steps = new[]
            {
                new { Ordinal = 0, InputTokens = 1200L, OutputTokens = 30L, CacheWriteTokens = 1000L, CacheReadTokens = 0L },
                new { Ordinal = 1, InputTokens = 1500L, OutputTokens = 10L, CacheWriteTokens = 0L, CacheReadTokens = 1000L },
            },
        });
    }

    [Fact]
    public async Task Answers_a_call_of_an_unknown_tool_with_an_error()
    {
        var (owner, _) = await CreateTenantWithDocumentAsync();
        var host = CreateHost(owner);
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.ToolCall("webSearch", """{"query":"notice"}"""));
        host.LlmClient.Replies.Enqueue(messages => FakeLlmClient.Text(FakeLlmClient.ToolResults(messages)[0]));

        var result = await host.AskAsync(Question);

        result.Value.Text.Should().Be("""{"error":"The tool does not exist."}""");
    }

    [Fact]
    public async Task Refuses_when_the_tenant_has_no_default_model()
    {
        var owner = await postgres.CreateTenantAsync();
        var host = CreateHost(owner);

        var result = await host.AskAsync(Question);

        result.Error.Should().Be(AgentErrors.ModelUnavailable);
        host.LlmClient.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Refuses_when_the_tenant_has_no_key_of_the_provider_of_its_default_model()
    {
        var owner = await postgres.CreateTenantAsync();
        await using (var context = postgres.CreateDbContext(owner))
        {
            (await context.Tenants.SingleAsync(TestContext.Current.CancellationToken)).ChangeLlmModels([TestLlmModels.Fast], TestLlmModels.Fast);
            await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var host = CreateHost(owner);

        var result = await host.AskAsync(Question);

        result.Error.Should().Be(AgentErrors.ModelUnavailable);
    }

    [Fact]
    public async Task Refuses_when_the_default_model_is_not_enabled()
    {
        var (owner, _) = await CreateTenantWithDocumentAsync();
        await using (var context = postgres.CreateDbContext(owner))
        {
            await context.Database.ExecuteSqlAsync(
                $"UPDATE tenants SET enabled_llm_model_ids = '{{}}'", TestContext.Current.CancellationToken);
        }

        var host = CreateHost(owner);

        var result = await host.AskAsync(Question);

        result.Error.Should().Be(AgentErrors.ModelUnavailable);
        host.LlmClient.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Marks_the_request_failed_when_the_model_fails()
    {
        var (owner, _) = await CreateTenantWithDocumentAsync();
        var host = CreateHost(owner);
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.ToolCall(SearchDocumentsTool.Name, $$"""{"query":"{{Passage}}"}"""));
        host.LlmClient.Replies.Enqueue(_ => throw new HttpRequestException("Provider unavailable."));

        var ask = () => host.AskAsync(Question);

        await ask.Should().ThrowAsync<HttpRequestException>();
        await using var context = postgres.CreateDbContext(owner);
        (await context.AgentRequests.Include(request => request.Steps).SingleAsync(TestContext.Current.CancellationToken))
            .Should().BeEquivalentTo(new { Status = AgentRequestStatus.Failed, Steps = new[] { new { Ordinal = 0 } } });
    }

    private AgentHost CreateHost(TestUser user, IReadOnlyDictionary<string, string?>? settings = null)
    {
        var host = new AgentHost(postgres, user, _embeddings, settings: settings);
        _hosts.Add(host);
        return host;
    }

    private async Task<(TestUser Owner, Document Document)> CreateTenantWithDocumentAsync()
    {
        var owner = await postgres.CreateTenantAsync();
        await AgentHost.ConfigureModelAsync(postgres, owner);
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Viewer)]);
        return (owner, await postgres.CreateSearchableDocumentAsync(owner, collection, _embeddings, [Passage]));
    }

    private async Task<AgentRequest?> ReadRequestAsync(TestUser user, Guid requestId)
    {
        await using var context = postgres.CreateDbContext(user);
        return await context.AgentRequests.AsNoTracking()
            .Include(request => request.Steps.OrderBy(step => step.Ordinal))
            .Include(request => request.Documents.OrderBy(document => document.Access))
            .SingleOrDefaultAsync(request => request.Id == requestId, TestContext.Current.CancellationToken);
    }
}
