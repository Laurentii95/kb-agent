namespace Backend.Infrastructure.RealTime;

/// <summary>The groups of the connections of the documents hub.</summary>
internal static class DocumentGroups
{
    private const string CollectionPrefix = "collection:";

    /// <summary>Names the group of the connections watching a collection.</summary>
    /// <param name="collectionId">The collection.</param>
    /// <returns>The name of the group.</returns>
    public static string OfCollection(Guid collectionId) => CollectionPrefix + collectionId;
}
