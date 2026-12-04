using System.ComponentModel;
using System.Text.Json;
using Backend.Application.Common.Abstractions;
using Backend.Application.Documents.Retrieval;
using Microsoft.Extensions.AI;

namespace Backend.Agent.Tools;

/// <summary>Searches the passages of the documents the user can read, by meaning and by words.</summary>
public sealed class SearchDocumentsTool : IAgentTool
{
    public const string Name = "searchDocuments";

    private const string Description =
        "Searches the user's documents by meaning and by words. Returns the best matching passages, best first, each with "
        + "the id and the name of its document and its chunk position. Search again with other words, or in another "
        + "language, when the passages do not answer the question.";

    private const int MaxQueryLength = 1000;

    private static readonly AIFunctionDeclaration ToolDeclaration = AgentTools.Declare<Arguments>(Name, Description);

    private readonly IDocumentRetrieval _retrieval;

    public SearchDocumentsTool(IDocumentRetrieval retrieval)
    {
        _retrieval = retrieval;
    }

    public AIFunctionDeclaration Declaration => ToolDeclaration;

    public async Task<AgentToolResult> InvokeAsync(ICurrentUser user, JsonElement arguments, CancellationToken cancellationToken)
    {
        var search = AgentTools.Read<Arguments>(arguments);
        if (search is null || string.IsNullOrWhiteSpace(search.Query) || search.Query.Length > MaxQueryLength)
        {
            return AgentToolResult.Error(AgentTools.InvalidArguments);
        }

        var hits = await _retrieval.SearchAsync(
            user, new SearchQuery(search.Query.Trim(), search.CollectionIds, search.Limit), cancellationToken);
        return AgentToolResult.Of(
            new Output(hits), hits.Select(hit => new RetrievedDocument(hit.DocumentId, hit.DocumentName)));
    }

    /// <summary>The parameters of the tool.</summary>
    /// <param name="Query">The words or the question to search for.</param>
    /// <param name="CollectionIds">The collections to search in; all the readable ones when omitted.</param>
    /// <param name="Limit">The largest number of passages to return.</param>
    public sealed record Arguments(
        [property: Description("The words or the question to search for.")] string Query,
        [property: Description("The ids of the collections to search in; every collection when omitted.")] IReadOnlyList<Guid>? CollectionIds = null,
        [property: Description("The largest number of passages to return.")] int? Limit = null);

    private sealed record Output(IReadOnlyList<ChunkHit> Results);
}
