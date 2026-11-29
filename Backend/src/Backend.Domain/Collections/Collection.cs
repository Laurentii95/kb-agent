namespace Backend.Domain.Collections;

/// <summary>A group of documents of a tenant, shared through grants; its documents inherit its permissions.</summary>
public sealed class Collection
{
    public const int NameMaxLength = 200;

    public const int DescriptionMaxLength = 2000;

    private Collection()
    {
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public Guid CreatedBy { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>The row version, changed by every save; an update based on an older version is a conflict.</summary>
    public uint Version { get; private set; }

    /// <summary>Creates a collection with a new identifier.</summary>
    /// <param name="tenantId">The tenant that owns the collection.</param>
    /// <param name="name">The name of the collection, unique in the tenant.</param>
    /// <param name="description">What the collection holds, if given.</param>
    /// <param name="createdBy">The user who creates the collection.</param>
    /// <param name="createdAt">The current time.</param>
    /// <returns>The new collection.</returns>
    public static Collection Create(Guid tenantId, string name, string? description, Guid createdBy, DateTimeOffset createdAt) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            Name = name,
            Description = description,
            CreatedBy = createdBy,
            CreatedAt = createdAt,
            UpdatedAt = createdAt,
        };

    /// <summary>Replaces the name and the description of the collection.</summary>
    /// <param name="name">The new name, unique in the tenant.</param>
    /// <param name="description">The new description, if any.</param>
    /// <param name="updatedAt">The current time.</param>
    public void Update(string name, string? description, DateTimeOffset updatedAt)
    {
        Name = name;
        Description = description;
        UpdatedAt = updatedAt;
    }
}
