namespace Backend.Domain.Tenants;

/// <summary>An isolated workspace that owns collections, documents and conversations.</summary>
public sealed class Tenant
{
    public const int NameMaxLength = 200;

    public const int LlmModelIdMaxLength = 100;

    /// <summary>The largest monthly usage limit, in US dollars.</summary>
    public const decimal UsageLimitMaxUsd = 1_000_000m;

    /// <summary>The number of decimals of a monthly usage limit, in US dollars.</summary>
    public const int UsageLimitDecimals = 2;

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

    /// <summary>
    /// The estimated cost of the models, in US dollars, the tenant may spend in a calendar month in UTC;
    /// <see langword="null"/> for no limit.
    /// </summary>
    public decimal? MonthlyUsageLimitUsd { get; private set; }

    /// <summary>Creates a tenant with a new identifier.</summary>
    /// <param name="name">The display name of the tenant.</param>
    /// <param name="createdAt">The current time.</param>
    /// <returns>The new tenant.</returns>
    public static Tenant Create(string name, DateTimeOffset createdAt) =>
        new() { Id = Guid.CreateVersion7(), Name = name, CreatedAt = createdAt };

    /// <summary>Unsets the model used when the user does not choose one, keeping the enabled models.</summary>
    public void UnsetDefaultLlmModel() => DefaultLlmModelId = null;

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

    /// <summary>Changes the estimated cost of the models the tenant may spend in a calendar month.</summary>
    /// <param name="limitUsd">The limit in US dollars, with at most two decimals, or <see langword="null"/> for no limit.</param>
    /// <exception cref="ArgumentOutOfRangeException">The limit is negative, too large or has more than two decimals.</exception>
    public void ChangeUsageLimit(decimal? limitUsd)
    {
        if (limitUsd is { } limit && !IsValidUsageLimit(limit))
        {
            throw new ArgumentOutOfRangeException(nameof(limitUsd), limitUsd, "The usage limit is not a valid amount.");
        }

        MonthlyUsageLimitUsd = limitUsd;
    }

    /// <summary>Tells whether an amount is a valid monthly usage limit.</summary>
    /// <param name="limitUsd">The amount, in US dollars.</param>
    /// <returns>Whether the amount is between zero and the largest limit, with at most two decimals.</returns>
    public static bool IsUsageLimit(decimal limitUsd) => IsValidUsageLimit(limitUsd);

    private static bool IsValidUsageLimit(decimal limitUsd) =>
        limitUsd is >= 0 and <= UsageLimitMaxUsd && decimal.Round(limitUsd, UsageLimitDecimals) == limitUsd;
}
