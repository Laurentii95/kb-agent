using System.Text.Json;
using AwesomeAssertions;
using Backend.Domain.Agent;
using Backend.Domain.Audit;
using Backend.Infrastructure.Agent;
using Backend.Testing;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Xunit;

namespace Backend.Infrastructure.Tests.Agent;

public sealed class AgentCheckpointsTests(PostgresFixture postgres)
{
    private const string Passage = "The notice period is ninety days";

    private static readonly DateTimeOffset Now = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

    private readonly EphemeralDataProtectionProvider _dataProtection = new();

    [Fact]
    public async Task Gives_back_the_conversation_of_a_paused_request_of_the_user()
    {
        var owner = await postgres.CreateTenantAsync();
        var request = await PauseAsync(owner, Now.AddHours(2));

        var messages = await TakeAsync(owner, request.Id, Now);

        messages.Should().NotBeNull();
        messages.Select(message => (message.Role, message.Text)).Should().Equal(
            (ChatRole.System, "Answer from the documents."),
            (ChatRole.User, "How long is the notice period?"),
            (ChatRole.Assistant, string.Empty),
            (ChatRole.Tool, string.Empty));
        messages[2].Contents.Should().ContainSingle().Which.Should().BeOfType<FunctionCallContent>()
            .Which.Should().BeEquivalentTo(new { CallId = "call-1", Name = "searchDocuments" });
        messages[3].Contents.Should().ContainSingle().Which.Should().BeOfType<FunctionResultContent>()
            .Which.Should().BeEquivalentTo(new { CallId = "call-1", Result = Passage });
    }

    [Fact]
    public async Task Stores_the_conversation_encrypted()
    {
        var owner = await postgres.CreateTenantAsync();
        await PauseAsync(owner, Now.AddHours(2));

        await using var context = postgres.CreateDbContext(owner);
        var checkpoint = await context.AgentRequestCheckpoints.SingleAsync(TestContext.Current.CancellationToken);

        checkpoint.ProtectedState.Should().NotContain(Passage);
    }

    [Fact]
    public async Task Gives_back_a_conversation_only_once()
    {
        var owner = await postgres.CreateTenantAsync();
        var request = await PauseAsync(owner, Now.AddHours(2));
        await TakeAsync(owner, request.Id, Now);

        var messages = await TakeAsync(owner, request.Id, Now);

        messages.Should().BeNull();
    }

    [Fact]
    public async Task Gives_back_nothing_once_the_checkpoint_expired_and_removes_it()
    {
        var owner = await postgres.CreateTenantAsync();
        var request = await PauseAsync(owner, Now.AddHours(2));

        var messages = await TakeAsync(owner, request.Id, Now.AddHours(2));

        messages.Should().BeNull();
        (await CountAsync(owner)).Should().Be(0);
    }

    [Fact]
    public async Task Never_gives_back_the_conversation_of_another_user()
    {
        var owner = await postgres.CreateTenantAsync();
        var member = await postgres.CreateMemberAsync(owner);
        var request = await PauseAsync(owner, Now.AddHours(2));

        var messages = await TakeAsync(member, request.Id, Now);

        messages.Should().BeNull();
        (await CountAsync(owner)).Should().Be(1);
    }

    [Fact]
    public async Task Never_gives_back_the_conversation_of_another_tenant()
    {
        var owner = await postgres.CreateTenantAsync();
        var other = await postgres.CreateTenantAsync();
        var request = await PauseAsync(owner, Now.AddHours(2));

        var messages = await TakeAsync(other, request.Id, Now);

        messages.Should().BeNull();
    }

    [Fact]
    public async Task Deletes_only_the_expired_checkpoints()
    {
        var owner = await postgres.CreateTenantAsync();
        await PauseAsync(owner, Now);
        var kept = await PauseAsync(owner, Now.AddMinutes(1));

        await using (var context = postgres.CreateDbContext(owner))
        {
            await new AgentCheckpoints(context, _dataProtection).DeleteExpiredAsync(Now, TestContext.Current.CancellationToken);
        }

        await using var reader = postgres.CreateDbContext(owner);
        (await reader.AgentRequestCheckpoints.Select(checkpoint => checkpoint.AgentRequestId).ToListAsync(TestContext.Current.CancellationToken))
            .Should().Equal(kept.Id);
    }

    private async Task<AgentRequest> PauseAsync(TestUser user, DateTimeOffset expiresAt)
    {
        var request = AgentRequest.Start(user.ActiveTenantId, (AuditActorType.User, user.Id), TestLlmModels.Fast, Now);
        request.AwaitConfirmation();
        await using var context = postgres.CreateDbContext(user);
        context.AgentRequests.Add(request);
        new AgentCheckpoints(context, _dataProtection).Add(request, Conversation(), expiresAt);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return request;
    }

    private async Task<IReadOnlyList<ChatMessage>?> TakeAsync(TestUser user, Guid agentRequestId, DateTimeOffset now)
    {
        await using var context = postgres.CreateDbContext(user);
        var messages = await new AgentCheckpoints(context, _dataProtection)
            .TakeAsync(user, agentRequestId, now, TestContext.Current.CancellationToken);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return messages;
    }

    private async Task<int> CountAsync(TestUser user)
    {
        await using var context = postgres.CreateDbContext(user);
        return await context.AgentRequestCheckpoints.CountAsync(TestContext.Current.CancellationToken);
    }

    private static List<ChatMessage> Conversation() =>
    [
        new(ChatRole.System, "Answer from the documents."),
        new(ChatRole.User, "How long is the notice period?"),
        new(ChatRole.Assistant, [new FunctionCallContent(
            "call-1", "searchDocuments", new Dictionary<string, object?> { ["query"] = JsonSerializer.SerializeToElement("notice") })]),
        new(ChatRole.Tool, [new FunctionResultContent("call-1", Passage)]),
    ];
}
