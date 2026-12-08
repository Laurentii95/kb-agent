using Backend.Application.Conversations.AskQuestion;
using Backend.Application.Tests.Collections;
using Backend.Testing;

namespace Backend.Application.Tests.Conversations.AskQuestion;

/// <summary>
/// An answer that used a forbidden document never reaches the model when its conversation continues: the scripted model
/// repeats everything it receives.
/// </summary>
public sealed class AskQuestionLeakTests(PostgresFixture postgres) : DocumentLeakTests(postgres, AskAsync)
{
    private static async Task<string> AskAsync(Probe probe)
    {
        await AgentHost.ConfigureModelAsync(probe.Postgres, probe.Caller);
        var conversation = await probe.Postgres.CreateConversationAsync(probe.Caller, [
            new StoredConversations.StoredTurn(
                "What does the document say?", $"It says {probe.Canary} [[{probe.DocumentId}]].", [probe.DocumentId], [probe.DocumentId]),
        ]);
        await using var host = new ApplicationHost(probe.Postgres, loggerFactory: probe.LoggerFactory);
        host.LlmClient.Replies.Enqueue(messages => FakeLlmClient.Text(string.Join(Environment.NewLine, messages.Select(message => message.Text))));

        var result = await new CollectionCaller(host).SendAsAsync(probe.Caller, new AskQuestionCommand(conversation.Id, "Repeat everything."));

        var sent = host.LlmClient.Requests.SelectMany(request => request.Messages).Select(message => message.Text);
        return string.Join(Environment.NewLine, sent) + result.Turn().Answer.Content;
    }
}
