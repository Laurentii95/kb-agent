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

    /// <summary>The catalog id of the model used when the user does not choose one, if any; always one of the enabled models.</summary>
    public string? DefaultLlmModelId { get; private set; }

    /// <summary>The catalog ids of the models the administrators enabled, those of providers without a key included.</summary>
    public IReadOnlyList<string> EnabledLlmModelIds { get; private set; } = [];

    /// <summary>Creates a tenant with a new identifier.</summary>
    /// <param name="name">The display name of the tenant.</param>
    /// <param name="createdAt">The current time.</param>
    /// <returns>The new tenant.</returns>
    public static Tenant Create(string name, DateTimeOffset createdAt) =>
        new() { Id = Guid.CreateVersion7(), Name = name, CreatedAt = createdAt };

    /// <summary>Changes the model used when the user does not choose one.</summary>
    /// <param name="modelId">The catalog id of the model, or <see langword="null"/> for none.</param>
    public void ChangeDefaultLlmModel(string? modelId) => DefaultLlmModelId = modelId;

    /// <summary>Changes the enabled models and the default model together.</summary>
    /// <param name="enabledModelIds">The catalog ids of the enabled models.</param>
    /// <param name="defaultModelId">The catalog id of the default model, one of the enabled models, or <see langword="null"/> for none.</param>
    /// <exception cref="ArgumentException">The default model is not one of the enabled models.</exception>
    public void ChangeLlmModels(IReadOnlyCollection<string> enabledModelIds, string? defaultModelId)
    {
        if (defaultModelId is not null && !enabledModelIds.Contains(defaultModelId))
        {
            throw new ArgumentException("The default model is one of the enabled models.", nameof(defaultModelId));
        }

        EnabledLlmModelIds = [.. enabledModelIds.Distinct()];
        DefaultLlmModelId = defaultModelId;
    }
}
