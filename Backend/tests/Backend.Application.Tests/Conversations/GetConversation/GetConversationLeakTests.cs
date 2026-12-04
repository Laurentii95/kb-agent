using System.Text.Json;
using Backend.Application.Conversations.GetConversation;
using Backend.Application.Tests.Collections;
using Backend.Testing;

namespace Backend.Application.Tests.Conversations.GetConversation;

/// <summary>An answer that used a forbidden document never shows its content when its conversation is read.</summary>
public sealed class GetConversationLeakTests(PostgresFixture postgres) : DocumentLeakTests(postgres, ReadAsync)
{
    private static async Task<string> ReadAsync(Probe probe)
    {
        var conversation = await probe.Postgres.CreateConversationAsync(probe.Caller, [
            new StoredConversations.StoredTurn(
                "What does the document say?", $"It says {probe.Canary} [[{probe.DocumentId}]].", [probe.DocumentId], [probe.DocumentId]),
        ]);
        await using var host = new ApplicationHost(probe.Postgres, loggerFactory: probe.LoggerFactory);

        var result = await new CollectionCaller(host).SendAsAsync(probe.Caller, new GetConversationQuery(conversation.Id));

        return JsonSerializer.Serialize(result.Value.Messages.Select(message => new { message.Role, message.Content, message.Hidden, message.Citations }));
    }
}
