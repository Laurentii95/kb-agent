using Backend.Domain.Llm;

namespace Backend.Application.Llm;

/// <summary>The models a tenant, or one of its users, can use, and the default model when it is one of them.</summary>
public sealed class TenantLlmModels
{
    private readonly IReadOnlyList<LlmModelOptions> _usable;

    private readonly string? _defaultModelId;

    private readonly bool _withheld;

    /// <summary>Creates the models of a tenant.</summary>
    /// <param name="usable">The usable models, in catalog order.</param>
    /// <param name="defaultModelId">The catalog id of the default model, or <see langword="null"/> when it is not usable.</param>
    public TenantLlmModels(IReadOnlyList<LlmModelOptions> usable, string? defaultModelId)
        : this(usable, defaultModelId, withheld: false)
    {
    }

    private TenantLlmModels(IReadOnlyList<LlmModelOptions> usable, string? defaultModelId, bool withheld)
    {
        _usable = usable;
        _defaultModelId = defaultModelId;
        _withheld = withheld;
    }

    /// <summary>The usable models, in catalog order.</summary>
    public IReadOnlyList<LlmModelOptions> Usable => _usable;

    /// <summary>The catalog id of the default model, or <see langword="null"/> when it is not usable.</summary>
    public string? DefaultModelId => _defaultModelId;

    /// <summary>Whether the tenant has usable models, but the access of the user allows none of them.</summary>
    public bool Withheld => _withheld;

    /// <summary>Finds a usable model.</summary>
    /// <param name="modelId">The catalog id of the model.</param>
    /// <returns>The model, or <see langword="null"/> when it is not usable.</returns>
    public LlmModelOptions? Find(string modelId) => FindUsable(modelId);

    /// <summary>Chooses the model a conversation continues with: its own while usable, the default otherwise.</summary>
    /// <param name="conversationModelId">The catalog id of the model of the conversation; none for a new one.</param>
    /// <returns>The catalog id of the model, or <see langword="null"/> when no model is usable.</returns>
    public string? Continuing(string? conversationModelId) =>
        (conversationModelId is null ? null : FindUsable(conversationModelId))?.Id ?? _defaultModelId;

    /// <summary>
    /// Keeps the models the access of a member allows; their default model is the one of the tenant when allowed, or
    /// else the first allowed model in catalog order.
    /// </summary>
    /// <param name="access">The access of the member.</param>
    /// <returns>The models the member can use.</returns>
    public TenantLlmModels AllowedBy(MemberLlmAccess access)
    {
        var allowed = _usable.Where(model => access.Allows(model.Provider, model.Category, model.Id)).ToList();
        var defaultModelId = allowed.Any(model => model.Id == _defaultModelId) ? _defaultModelId : allowed.FirstOrDefault()?.Id;
        return new TenantLlmModels(allowed, defaultModelId, withheld: _usable.Count > 0 && allowed.Count == 0);
    }

    private LlmModelOptions? FindUsable(string modelId) => _usable.FirstOrDefault(model => model.Id == modelId);
}
