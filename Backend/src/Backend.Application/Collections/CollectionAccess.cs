using Backend.Application.Common.Abstractions;
using Backend.Domain.Collections;

namespace Backend.Application.Collections;

/// <summary>
/// The permission filter of the collections: a user sees only the collections they have a grant on, while they are a
/// member of the active tenant.
/// </summary>
public static class CollectionAccess
{
    /// <summary>Queries the collections of the active tenant the user has a grant on, if they are still a member of it.</summary>
    /// <param name="dbContext">The data of the active tenant.</param>
    /// <param name="userId">The user whose membership and grants filter the collections.</param>
    /// <returns>The readable collections, with the level of access of the user, as a query to compose.</returns>
    public static IQueryable<ReadableCollection> ReadableBy(this IAppDbContext dbContext, Guid userId) =>
        from collection in dbContext.Collections
        join grant in dbContext.CollectionGrants on collection.Id equals grant.CollectionId
        where grant.PrincipalType == PrincipalType.User && grant.PrincipalId == userId
            && dbContext.Memberships.Any(membership => membership.UserId == userId)
        select new ReadableCollection { Collection = collection, Access = grant.Level };
}
