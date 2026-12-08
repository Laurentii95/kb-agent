using Backend.Application.Common.Abstractions;
using Backend.Application.Documents;
using Backend.Domain.Agent;
using Backend.Domain.Documents;

namespace Backend.Application.Agent;

/// <summary>The access rule of what the agent produced: it stays visible only while its user can read every document it retrieved.</summary>
public static class AgentRequestAccess
{
    /// <summary>Queries the requests to the agent that retrieved a document the user can no longer read.</summary>
    /// <param name="dbContext">The data of the active tenant.</param>
    /// <param name="userId">The user whose grants filter the documents.</param>
    /// <returns>The identifiers of the requests, as a query to compose.</returns>
    public static IQueryable<Guid> RequestsRetrievingUnreadableDocuments(this IAppDbContext dbContext, Guid userId)
    {
        var readable = dbContext.ReadableDocumentsBy(userId)
            .Where(candidate => candidate.Document.Status == DocumentStatus.Ready)
            .Select(candidate => candidate.Document.Id);
        return dbContext.AgentRequests
            .Where(request => request.Documents.Any(document =>
                document.Access == AgentDocumentAccess.Retrieved && !readable.Contains(document.DocumentId)))
            .Select(request => request.Id);
    }
}
