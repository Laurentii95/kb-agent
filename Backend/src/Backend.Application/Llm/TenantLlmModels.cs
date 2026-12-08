namespace Backend.Application.Llm;

/// <summary>The models a tenant can use, and its default model when it is one of them.</summary>
public sealed class TenantLlmModels
{
    private readonly IReadOnlyList<LlmModelOptions> _usable;

    private readonly string? _defaultModelId;

    /// <summary>Creates the models of a tenant.</summary>
    /// <param name="usable">The usable models, in catalog order.</param>
    /// <param name="defaultModelId">The catalog id of the default model, or <see langword="null"/> when it is not usable.</param>
    public TenantLlmModels(IReadOnlyList<LlmModelOptions> usable, string? defaultModelId)
    {
        _usable = usable;
        _defaultModelId = defaultModelId;
    }

    /// <summary>The usable models, in catalog order.</summary>
    public IReadOnlyList<LlmModelOptions> Usable => _usable;

    /// <summary>The catalog id of the default model, or <see langword="null"/> when it is not usable.</summary>
    public string? DefaultModelId => _defaultModelId;

    /// <summary>Finds a usable model.</summary>
    /// <param name="modelId">The catalog id of the model.</param>
    /// <returns>The model, or <see langword="null"/> when it is not usable.</returns>
    public LlmModelOptions? Find(string modelId) => FindUsable(modelId);

    /// <summary>Chooses the model a conversation continues with: its own while usable, the default otherwise.</summary>
    /// <param name="conversationModelId">The catalog id of the model of the conversation; none for a new one.</param>
    /// <returns>The catalog id of the model, or <see langword="null"/> when no model is usable.</returns>
    public string? Continuing(string? conversationModelId) =>
        (conversationModelId is null ? null : FindUsable(conversationModelId))?.Id ?? _defaultModelId;

    private LlmModelOptions? FindUsable(string modelId) => _usable.FirstOrDefault(model => model.Id == modelId);
}
