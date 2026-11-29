namespace Backend.Domain.Collections;

/// <summary>The permission of a principal on a collection and on its documents.</summary>
public sealed class CollectionGrant
{
    private CollectionGrant()
    {
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public Guid CollectionId { get; private set; }

    public PrincipalType PrincipalType { get; private set; }

    public Guid PrincipalId { get; private set; }

    public GrantLevel Level { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Grants a user a level of access to a collection, with a new identifier.</summary>
    /// <param name="collection">The collection the access is granted on.</param>
    /// <param name="userId">The user who receives the access.</param>
    /// <param name="level">The level of access.</param>
    /// <param name="createdAt">The current time.</param>
    /// <returns>The new grant.</returns>
    public static CollectionGrant ForUser(Collection collection, Guid userId, GrantLevel level, DateTimeOffset createdAt) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            TenantId = collection.TenantId,
            CollectionId = collection.Id,
            PrincipalType = PrincipalType.User,
            PrincipalId = userId,
            Level = level,
            CreatedAt = createdAt,
        };
}
