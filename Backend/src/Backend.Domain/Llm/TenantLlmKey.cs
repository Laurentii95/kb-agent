namespace Backend.Domain.Llm;

/// <summary>The API key of an LLM provider entered by the owner of a tenant, stored encrypted.</summary>
public sealed class TenantLlmKey
{
    /// <summary>The number of trailing characters of a key kept in clear, so the owner can recognize it.</summary>
    public const int SuffixLength = 4;

    private TenantLlmKey()
    {
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public LlmProvider Provider { get; private set; }

    /// <summary>The key, encrypted; readable only with the Data Protection key ring.</summary>
    public string ProtectedKey { get; private set; } = string.Empty;

    /// <summary>The last characters of the key, the only part ever shown again.</summary>
    public string KeySuffix { get; private set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Creates the key of a provider with a new identifier.</summary>
    /// <param name="tenantId">The tenant that uses the key.</param>
    /// <param name="provider">The provider the key belongs to.</param>
    /// <param name="protectedKey">The encrypted key.</param>
    /// <param name="keySuffix">The last characters of the key in clear.</param>
    /// <param name="updatedAt">The current time.</param>
    /// <returns>The new key.</returns>
    public static TenantLlmKey Create(
        Guid tenantId, LlmProvider provider, string protectedKey, string keySuffix, DateTimeOffset updatedAt) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            Provider = provider,
            ProtectedKey = protectedKey,
            KeySuffix = keySuffix,
            UpdatedAt = updatedAt,
        };

    /// <summary>Replaces the key with a new one of the same provider.</summary>
    /// <param name="protectedKey">The new encrypted key.</param>
    /// <param name="keySuffix">The last characters of the new key in clear.</param>
    /// <param name="updatedAt">The current time.</param>
    public void Replace(string protectedKey, string keySuffix, DateTimeOffset updatedAt)
    {
        ProtectedKey = protectedKey;
        KeySuffix = keySuffix;
        UpdatedAt = updatedAt;
    }
}
