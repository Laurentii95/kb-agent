using System.ComponentModel;
using System.Text.Json;
using Backend.Application.Common.Abstractions;
using Backend.Application.Common.Paging;
using Backend.Application.Documents;
using Backend.Domain.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;

namespace Backend.Agent.Tools;

/// <summary>Lists the ready documents the user can read, newest first.</summary>
public sealed class ListDocumentsTool : IAgentTool
{
    public const string Name = "listDocuments";

    /// <summary>The largest number of documents of one page.</summary>
    public const int MaxLimit = 50;

    private const int DefaultLimit = 20;

    private const string Description =
        "Lists the user's documents, newest first, with their id, name, collection and upload time, optionally filtered "
        + "by collection, by upload time or by a text the name contains. Use it to find documents by name or date, or to "
        + "know which documents exist; it returns no content.";

    private static readonly AIFunctionDeclaration ToolDeclaration = AgentTools.Declare<Arguments>(Name, Description);

    private readonly IAppDbContext _dbContext;

    public ListDocumentsTool(IAppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public AIFunctionDeclaration Declaration => ToolDeclaration;

    public async Task<AgentToolResult> InvokeAsync(ICurrentUser user, JsonElement arguments, CancellationToken cancellationToken)
    {
        var list = AgentTools.Read<Arguments>(arguments);
        if (list is null || list.Offset < 0 || list.Limit is < 1 or > MaxLimit)
        {
            return AgentToolResult.Error(AgentTools.InvalidArguments);
        }

        if (user.UserId is not { } userId)
        {
            return AgentToolResult.Of(new Output([], 0, list.Offset, list.Limit), []);
        }

        var page = await Filter(_dbContext.ReadableDocumentsBy(userId).AsNoTracking(), list)
            .OrderByDescending(readable => readable.Document.CreatedAt)
            .ThenBy(readable => readable.Document.Id)
            .Select(readable => new ListedDocument(
                readable.Document.Id, readable.Document.Name, readable.Document.CollectionId, readable.Document.CreatedAt))
            .ToPagedResultAsync(new PageRequest(list.Offset, list.Limit), cancellationToken);
        return AgentToolResult.Of(
            new Output(page.Items, page.TotalCount, page.Offset, page.Limit),
            page.Items.Select(document => new RetrievedDocument(document.DocumentId, document.Name)));
    }

    private static IQueryable<ReadableDocument> Filter(IQueryable<ReadableDocument> query, Arguments list)
    {
        query = query.Where(readable => readable.Document.Status == DocumentStatus.Ready);
        if (list.CollectionId is { } collectionId)
        {
            query = query.Where(readable => readable.Document.CollectionId == collectionId);
        }

        if (list.CreatedFrom?.ToUniversalTime() is { } createdFrom)
        {
            query = query.Where(readable => readable.Document.CreatedAt >= createdFrom);
        }

        if (list.CreatedTo?.ToUniversalTime() is { } createdTo)
        {
            query = query.Where(readable => readable.Document.CreatedAt < createdTo);
        }

        if (string.IsNullOrWhiteSpace(list.Search))
        {
            return query;
        }

        var text = list.Search.Trim().ToLowerInvariant();
        return query.Where(readable => readable.Document.Name.ToLower().Contains(text));
    }

    /// <summary>The parameters of the tool.</summary>
    /// <param name="CollectionId">The collection whose documents are listed; every collection when omitted.</param>
    /// <param name="CreatedFrom">The earliest upload time, inclusive.</param>
    /// <param name="CreatedTo">The latest upload time, exclusive.</param>
    /// <param name="Search">A text the name contains, ignoring case.</param>
    /// <param name="Offset">The number of documents skipped.</param>
    /// <param name="Limit">The largest number of documents returned.</param>
    public sealed record Arguments(
        [property: Description("The id of the collection whose documents are listed; every collection when omitted.")] Guid? CollectionId = null,
        [property: Description("The earliest upload time, inclusive, in ISO 8601 with an offset.")] DateTimeOffset? CreatedFrom = null,
        [property: Description("The latest upload time, exclusive, in ISO 8601 with an offset.")] DateTimeOffset? CreatedTo = null,
        [property: Description("A text the name of the document contains, ignoring case.")] string? Search = null,
        [property: Description("The number of documents to skip, for the next pages.")] int Offset = 0,
        [property: Description("The largest number of documents to return, from 1 to 50.")] int Limit = DefaultLimit);

    private sealed record ListedDocument(Guid DocumentId, string Name, Guid CollectionId, DateTimeOffset CreatedAt);

    private sealed record Output(IReadOnlyList<ListedDocument> Documents, int TotalCount, int Offset, int Limit);
}
