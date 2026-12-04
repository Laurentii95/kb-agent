using Backend.Agent.Tools;
using Backend.Testing;

namespace Backend.Agent.Tests.Tools;

public sealed class SearchDocumentsToolLeakTests(PostgresFixture postgres)
    : ToolLeakTests<SearchDocumentsTool>(
        postgres, probe => $$"""{"query":"{{probe.Canary}}","collectionIds":["{{probe.CollectionId}}"]}""");
