namespace Backend.Testing;

/// <summary>The model catalog of the tests.</summary>
public static class TestLlmModels
{
    /// <summary>A fast model of Anthropic.</summary>
    public const string Fast = "test-fast";

    /// <summary>An advanced model of Anthropic.</summary>
    public const string Advanced = "test-advanced";

    /// <summary>A balanced model of OpenAI.</summary>
    public const string OpenAI = "test-openai";

    /// <summary>Adds the catalog to the configuration of a test host.</summary>
    /// <param name="settings">The configuration of the host.</param>
    public static void AddSettings(IDictionary<string, string?> settings)
    {
        AddModel(settings, index: 0, Fast, "Anthropic", "claude-test-fast", "Fast", "Test Fast");
        AddModel(settings, index: 1, Advanced, "Anthropic", "claude-test-advanced", "Advanced", "Test Advanced");
        AddModel(settings, index: 2, OpenAI, "OpenAI", "gpt-test", "Balanced", "Test OpenAI");
    }

    private static void AddModel(
        IDictionary<string, string?> settings, int index, string id, string provider, string modelId, string category, string name)
    {
        var prefix = $"LlmModels:Models:{index}:";
        settings[prefix + "Id"] = id;
        settings[prefix + "Provider"] = provider;
        settings[prefix + "ModelId"] = modelId;
        settings[prefix + "DisplayName"] = name;
        settings[prefix + "Category"] = category;
        settings[prefix + "InputPricePerMillionTokens"] = "1";
        settings[prefix + "OutputPricePerMillionTokens"] = "5";
        settings[prefix + "CacheWritePricePerMillionTokens"] = "1.25";
        settings[prefix + "CacheReadPricePerMillionTokens"] = "0.1";
    }
}
