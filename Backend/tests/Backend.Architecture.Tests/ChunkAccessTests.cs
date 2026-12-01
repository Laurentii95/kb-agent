using Xunit;

namespace Backend.Architecture.Tests;

public sealed class ChunkAccessTests
{
    private const string ChunksTable = "document_chunks";

    private const string SolutionFile = "Backend.slnx";

    private const string SourceDirectory = "src";

    private const string MigrationsDirectory = "Backend.Infrastructure/Persistence/Migrations/";

    private static readonly string[] ChunkServices =
    [
        "Backend.Infrastructure/Ingestion/DocumentChunkStore.cs",
        "Backend.Infrastructure/Retrieval/DocumentRetrieval.cs",
    ];

    [Fact]
    public void Chunks_are_accessed_only_by_the_chunk_store_and_the_retrieval_service()
    {
        var sources = Path.Combine(SolutionDirectory(), SourceDirectory);

        var violations = Directory.EnumerateFiles(sources, "*.cs", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(sources, file).Replace(Path.DirectorySeparatorChar, '/'))
            .Where(file => !file.StartsWith(MigrationsDirectory, StringComparison.Ordinal) && !ChunkServices.Contains(file))
            .Where(file => File.ReadAllText(Path.Combine(sources, file)).Contains(ChunksTable, StringComparison.Ordinal))
            .ToList();

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    private static string SolutionDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, SolutionFile)))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException($"{SolutionFile} was not found above the test output.");
    }
}
