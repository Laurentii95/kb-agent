using System.ComponentModel;
using System.Text.Json;
using Backend.Application.Common.Abstractions;
using Backend.Application.Documents.Retrieval;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;

namespace Backend.Agent.Tools;

/// <summary>Reads a bounded range of the chunks of a document the user can read.</summary>
public sealed class ReadDocumentTool : IAgentTool
{
    public const string Name = "readDocument";

    /// <summary>The result for a document that does not exist or that the user cannot read, which are not told apart.</summary>
    public const string DocumentNotFound = "Document not found.";

    private const string Description =
        "Reads consecutive chunks of a document, from its first chunk (position 0) on, to see the context of a passage "
        + "found by searchDocuments. Returns the chunks with their position and page, and the number of chunks of the "
        + "document. Reads a few chunks per call: never a whole long document.";

    private static readonly AIFunctionDeclaration ToolDeclaration = AgentTools.Declare<Arguments>(Name, Description);

    private readonly IDocumentRetrieval _retrieval;

    private readonly AgentOptions _options;

    public ReadDocumentTool(IDocumentRetrieval retrieval, IOptions<AgentOptions> options)
    {
        _retrieval = retrieval;
        _options = options.Value;
    }

    public AIFunctionDeclaration Declaration => ToolDeclaration;

    public async Task<AgentToolResult> InvokeAsync(ICurrentUser user, JsonElement arguments, CancellationToken cancellationToken)
    {
        var read = AgentTools.Read<Arguments>(arguments);
        if (read is null || read.FirstChunk < 0 || read.ChunkCount < 1)
        {
            return AgentToolResult.Error(AgentTools.InvalidArguments);
        }

        if (read.ChunkCount > _options.MaxReadChunks)
        {
            return AgentToolResult.Error(
                $"Read at most {_options.MaxReadChunks} chunks per call: narrow the range to the chunks you need.");
        }

        var range = await _retrieval.ReadAsync(
            user, read.DocumentId, new ChunkRange(read.FirstChunk, read.ChunkCount), cancellationToken);
        return range is null
            ? AgentToolResult.Error(DocumentNotFound)
            : AgentToolResult.Of(range, [new RetrievedDocument(range.DocumentId, range.DocumentName)]);
    }

    /// <summary>The parameters of the tool.</summary>
    /// <param name="DocumentId">The document to read.</param>
    /// <param name="FirstChunk">The position of the first chunk to read, from zero.</param>
    /// <param name="ChunkCount">How many chunks to read.</param>
    public sealed record Arguments(
        [property: Description("The id of the document to read.")] Guid DocumentId,
        [property: Description("The position of the first chunk to read, from 0.")] int FirstChunk,
        [property: Description("How many consecutive chunks to read.")] int ChunkCount);
}
