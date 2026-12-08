using AwesomeAssertions;
using Backend.Agent.Tools;
using Backend.Domain.Agent;
using Backend.Domain.Collections;
using Backend.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Xunit;

namespace Backend.Agent.Tests;

public sealed class AgentUsageLimitTests(PostgresFixture postgres) : IAsyncDisposable
{
    private const string Question = "How long is the notice period?";

    private const string Passage = "The notice period is ninety days";

    private static readonly Dictionary<string, string?> SmallOutput = new() { ["Agent:MaxOutputTokens"] = "1000" };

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
    public async Task Charges_the_tenant_with_the_estimated_cost_of_every_step()
    {
        var owner = await CreateTenantWithDocumentAsync();
        var host = CreateHost(owner);
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.ToolCall(
            SearchDocumentsTool.Name, $$"""{"query":"{{Passage}}"}""", new UsageDetails { InputTokenCount = 1000, OutputTokenCount = 100 }));
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text(
            "Ninety days.", new UsageDetails { InputTokenCount = 1500, OutputTokenCount = 10 }));

        var result = await host.AskAsync(Question);

        result.IsSuccess.Should().BeTrue();
        (await SpentAsync(owner)).Should().Be(0.00305m);
    }

    [Fact]
    public async Task Refuses_a_request_once_the_tenant_reached_its_usage_limit()
    {
        var owner = await CreateTenantWithDocumentAsync();
        await SetLimitAsync(owner, 0m);
        var host = CreateHost(owner);

        var result = await host.AskAsync(Question);

        result.Error.Should().Be(AgentErrors.UsageLimitReached);
        host.LlmClient.Requests.Should().BeEmpty();
        await using var context = postgres.CreateDbContext(owner);
        (await context.AgentRequests.AnyAsync(TestContext.Current.CancellationToken)).Should().BeFalse();
    }

    [Fact]
    public async Task Fails_the_request_before_a_step_that_would_exceed_the_usage_limit()
    {
        var owner = await CreateTenantWithDocumentAsync();
        await SetLimitAsync(owner, 0.01m);
        var host = CreateHost(owner, SmallOutput);
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.ToolCall(
            SearchDocumentsTool.Name, $$"""{"query":"{{Passage}}"}""", new UsageDetails { InputTokenCount = 4000, OutputTokenCount = 500 }));
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("Ninety days."));

        var result = await host.AskAsync(Question);

        result.Error.Should().Be(AgentErrors.UsageLimitReached);
        host.LlmClient.Requests.Should().ContainSingle();
        (await SpentAsync(owner)).Should().Be(0.0065m);
        await using var context = postgres.CreateDbContext(owner);
        (await context.AgentRequests.Include(request => request.Steps).SingleAsync(TestContext.Current.CancellationToken))
            .Should().BeEquivalentTo(new { Status = AgentRequestStatus.Failed, Steps = new[] { new { Ordinal = 0 } } });
    }

    [Fact]
    public async Task Refuses_a_request_once_the_member_reached_their_usage_limit()
    {
        var owner = await CreateTenantWithDocumentAsync();
        var member = await postgres.CreateMemberAsync(owner);
        await postgres.SetMemberLlmAccessAsync(owner, member.Id, access => access.ChangeUsageLimit(0m));
        var host = CreateHost(member);

        var result = await host.AskAsync(Question);

        result.Error.Should().Be(AgentErrors.MemberUsageLimitReached);
        host.LlmClient.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task Fails_the_request_before_a_step_that_would_exceed_the_limit_of_the_member()
    {
        var owner = await CreateTenantWithDocumentAsync();
        var member = await postgres.CreateMemberAsync(owner);
        await postgres.SetMemberLlmAccessAsync(owner, member.Id, access => access.ChangeUsageLimit(0.01m));
        var host = CreateHost(member, SmallOutput);
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.ToolCall(
            SearchDocumentsTool.Name, $$"""{"query":"{{Passage}}"}""", new UsageDetails { InputTokenCount = 4000, OutputTokenCount = 500 }));
        host.LlmClient.Replies.Enqueue(_ => FakeLlmClient.Text("Ninety days."));

        var result = await host.AskAsync(Question);

        result.Error.Should().Be(AgentErrors.MemberUsageLimitReached);
        host.LlmClient.Requests.Should().ContainSingle();
        (await SpentAsync(owner)).Should().Be(0.0065m);
    }

    [Fact]
    public async Task Charges_nothing_for_a_step_the_model_failed()
    {
        var owner = await CreateTenantWithDocumentAsync();
        var host = CreateHost(owner);
        host.LlmClient.Replies.Enqueue(_ => throw new HttpRequestException("Provider unavailable."));

        var ask = () => host.AskAsync(Question);

        await ask.Should().ThrowAsync<HttpRequestException>();
        (await SpentAsync(owner)).Should().Be(0m);
    }

    private AgentHost CreateHost(TestUser user, IReadOnlyDictionary<string, string?>? settings = null)
    {
        var host = new AgentHost(postgres, user, _embeddings, settings: settings);
        _hosts.Add(host);
        return host;
    }

    private async Task<TestUser> CreateTenantWithDocumentAsync()
    {
        var owner = await postgres.CreateTenantAsync();
        await AgentHost.ConfigureModelAsync(postgres, owner);
        var collection = await postgres.CreateCollectionAsync(owner, [(owner, GrantLevel.Viewer)]);
        await postgres.CreateSearchableDocumentAsync(owner, collection, _embeddings, [Passage]);
        return owner;
    }

    private async Task SetLimitAsync(TestUser owner, decimal limitUsd)
    {
        await using var context = postgres.CreateDbContext(owner);
        (await context.Tenants.SingleAsync(TestContext.Current.CancellationToken)).ChangeUsageLimit(limitUsd);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private async Task<decimal> SpentAsync(TestUser user)
    {
        await using var context = postgres.CreateDbContext(user);
        return await context.TenantMonthlyUsages.Select(usage => usage.CostUsd).SingleOrDefaultAsync(TestContext.Current.CancellationToken);
    }
}
