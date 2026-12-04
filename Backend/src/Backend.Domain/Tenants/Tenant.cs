namespace Backend.Domain.Tenants;

/// <summary>An isolated workspace that owns collections, documents and conversations.</summary>
public sealed class Tenant
{
    public const int NameMaxLength = 200;

    public const int LlmModelIdMaxLength = 100;

    private Tenant()
    {
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>The catalog id of the model used when the user does not choose one, if any.</summary>
    public string? DefaultLlmModelId { get; private set; }

    /// <summary>Creates a tenant with a new identifier.</summary>
    /// <param name="name">The display name of the tenant.</param>
    /// <param name="createdAt">The current time.</param>
    /// <returns>The new tenant.</returns>
    public static Tenant Create(string name, DateTimeOffset createdAt) =>
        new() { Id = Guid.CreateVersion7(), Name = name, CreatedAt = createdAt };

    /// <summary>Changes the model used when the user does not choose one.</summary>
    /// <param name="modelId">The catalog id of the model, or <see langword="null"/> for none.</param>
    public void ChangeDefaultLlmModel(string? modelId) => DefaultLlmModelId = modelId;
}
