using Backend.Agent.Tools;
using Backend.Testing;

namespace Backend.Agent.Tests.Tools;

public sealed class ListDocumentsToolLeakTests(PostgresFixture postgres)
    : ToolLeakTests<ListDocumentsTool>(postgres, probe => $$"""{"collectionId":"{{probe.CollectionId}}"}""");
