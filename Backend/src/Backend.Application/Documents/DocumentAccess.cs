using Backend.Application.Collections;
using Backend.Application.Common.Abstractions;

namespace Backend.Application.Documents;

/// <summary>The permission filter of the documents: a user sees only the documents of the collections they have a grant on.</summary>
public static class DocumentAccess
{
    /// <summary>Queries the documents of the active tenant whose collection the user has a grant on.</summary>
    /// <param name="dbContext">The data of the active tenant.</param>
    /// <param name="userId">The user whose grants filter the documents.</param>
    /// <returns>The readable documents, with the level of access of the user, as a query to compose.</returns>
    public static IQueryable<ReadableDocument> ReadableDocumentsBy(this IAppDbContext dbContext, Guid userId) =>
        from document in dbContext.Documents
        join readable in dbContext.ReadableBy(userId) on document.CollectionId equals readable.Collection.Id
        select new ReadableDocument { Document = document, Access = readable.Access };
}
