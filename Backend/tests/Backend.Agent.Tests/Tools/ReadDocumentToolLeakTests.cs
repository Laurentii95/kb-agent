using Backend.Agent.Tools;
using Backend.Testing;

namespace Backend.Agent.Tests.Tools;

public sealed class ReadDocumentToolLeakTests(PostgresFixture postgres)
    : ToolLeakTests<ReadDocumentTool>(
        postgres, probe => $$"""{"documentId":"{{probe.DocumentId}}","firstChunk":0,"chunkCount":1}""");
