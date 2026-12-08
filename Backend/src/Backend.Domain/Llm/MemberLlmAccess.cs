using Backend.Domain.Tenants;

namespace Backend.Domain.Llm;

/// <summary>
/// The models a member of a tenant can use among those the tenant can use, and the estimated cost they may spend in a
/// calendar month; a member without one can use every model of the tenant, without a limit of their own.
/// </summary>
public sealed class MemberLlmAccess
{
    private bool _allModels = true;

    private IReadOnlyList<LlmProvider> _providers = [];

    private IReadOnlyList<LlmModelCategory> _categories = [];

    private IReadOnlyList<string> _modelIds = [];

    private MemberLlmAccess()
    {
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    public Guid MembershipId { get; private set; }

    /// <summary>Whether the member can use every model of the tenant, whatever the selections.</summary>
    public bool AllModels { get => _allModels; private set => _allModels = value; }

    /// <summary>The providers whose models the member can use.</summary>
    public IReadOnlyList<LlmProvider> Providers { get => _providers; private set => _providers = value; }

    /// <summary>The categories whose models the member can use.</summary>
    public IReadOnlyList<LlmModelCategory> Categories { get => _categories; private set => _categories = value; }

    /// <summary>The catalog ids of the single models the member can use.</summary>
    public IReadOnlyList<string> ModelIds { get => _modelIds; private set => _modelIds = value; }

    /// <summary>
    /// The estimated cost of the models, in US dollars, the member may spend in a calendar month in UTC;
    /// <see langword="null"/> for no limit of their own.
    /// </summary>
    public decimal? MonthlyUsageLimitUsd { get; private set; }

    /// <summary>Creates the access of a member to every model of the tenant, without a limit, with a new identifier.</summary>
    /// <param name="tenantId">The tenant of the member.</param>
    /// <param name="membershipId">The membership of the member.</param>
    /// <returns>The new access.</returns>
    public static MemberLlmAccess Create(Guid tenantId, Guid membershipId) =>
        new() { Id = Guid.CreateVersion7(), TenantId = tenantId, MembershipId = membershipId };

    /// <summary>Changes the models the member can use.</summary>
    /// <param name="allModels">Whether the member can use every model of the tenant; the selections are then cleared.</param>
    /// <param name="providers">The providers whose models the member can use.</param>
    /// <param name="categories">The categories whose models the member can use.</param>
    /// <param name="modelIds">The catalog ids of the single models the member can use.</param>
    public void ChangeModels(
        bool allModels,
        IReadOnlyCollection<LlmProvider> providers,
        IReadOnlyCollection<LlmModelCategory> categories,
        IReadOnlyCollection<string> modelIds)
    {
        _allModels = allModels;
        _providers = allModels ? [] : [.. providers.Distinct().Order()];
        _categories = allModels ? [] : [.. categories.Distinct().Order()];
        _modelIds = allModels ? [] : [.. modelIds.Distinct().Order(StringComparer.Ordinal)];
    }

    /// <summary>Tells whether the models the member can use are the same as the given ones.</summary>
    /// <param name="allModels">Whether the member can use every model of the tenant.</param>
    /// <param name="providers">The providers whose models the member can use.</param>
    /// <param name="categories">The categories whose models the member can use.</param>
    /// <param name="modelIds">The catalog ids of the single models the member can use.</param>
    /// <returns>Whether nothing would change.</returns>
    public bool HasModels(
        bool allModels,
        IReadOnlyCollection<LlmProvider> providers,
        IReadOnlyCollection<LlmModelCategory> categories,
        IReadOnlyCollection<string> modelIds) =>
        _allModels == allModels
        && (allModels
            || (_providers.SequenceEqual(providers.Distinct().Order())
                && _categories.SequenceEqual(categories.Distinct().Order())
                && _modelIds.SequenceEqual(modelIds.Distinct().Order(StringComparer.Ordinal))));

    /// <summary>Changes the estimated cost of the models the member may spend in a calendar month.</summary>
    /// <param name="limitUsd">The limit in US dollars, with at most two decimals, or <see langword="null"/> for no limit.</param>
    /// <exception cref="ArgumentOutOfRangeException">The limit is negative, too large or has more than two decimals.</exception>
    public void ChangeUsageLimit(decimal? limitUsd)
    {
        if (limitUsd is { } limit && !Tenant.IsUsageLimit(limit))
        {
            throw new ArgumentOutOfRangeException(nameof(limitUsd), limitUsd, "The usage limit is not a valid amount.");
        }

        MonthlyUsageLimitUsd = limitUsd;
    }

    /// <summary>Tells whether the member can use a model of the tenant.</summary>
    /// <param name="provider">The provider of the model.</param>
    /// <param name="category">The category of the model.</param>
    /// <param name="modelId">The catalog id of the model.</param>
    /// <returns>Whether the member can use every model, or the provider, the category or the model is selected.</returns>
    public bool Allows(LlmProvider provider, LlmModelCategory category, string modelId) =>
        _allModels || _providers.Contains(provider) || _categories.Contains(category) || _modelIds.Contains(modelId);
}
