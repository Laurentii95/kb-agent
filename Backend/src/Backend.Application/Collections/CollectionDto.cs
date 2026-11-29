using Backend.Domain.Collections;

namespace Backend.Application.Collections;

/// <summary>A collection, as the current user sees it.</summary>
/// <param name="Id">The identifier of the collection.</param>
/// <param name="Name">The name, unique in the tenant.</param>
/// <param name="Description">What the collection holds, if given.</param>
/// <param name="Access">The level of access of the current user.</param>
/// <param name="CreatedAt">When the collection was created.</param>
/// <param name="UpdatedAt">When the collection was last changed.</param>
/// <param name="Version">The row version, sent back with an update.</param>
public sealed record CollectionDto(
    Guid Id,
    string Name,
    string? Description,
    GrantLevel Access,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    uint Version)
{
    /// <summary>Describes a collection with the access of the current user.</summary>
    /// <param name="collection">The collection.</param>
    /// <param name="access">The level of access of the current user.</param>
    /// <returns>The description of the collection.</returns>
    public static CollectionDto From(Collection collection, GrantLevel access) =>
        new(collection.Id, collection.Name, collection.Description, access, collection.CreatedAt, collection.UpdatedAt,
            collection.Version);
}
