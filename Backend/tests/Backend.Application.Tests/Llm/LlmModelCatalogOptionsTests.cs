using AwesomeAssertions;
using Backend.Application;
using Backend.Application.Llm;
using Backend.Domain.Llm;
using Backend.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace Backend.Application.Tests.Llm;

public sealed class LlmModelCatalogOptionsTests
{
    [Fact]
    public void Accepts_a_complete_catalog()
    {
        var options = ResolveOptions([]);

        options.Models.Should().BeEquivalentTo(new[]
        {
            new { Id = TestLlmModels.Fast, Provider = LlmProvider.Anthropic, Category = LlmModelCategory.Fast, InputPricePerMillionTokens = 1m },
            new { Id = TestLlmModels.Advanced, Provider = LlmProvider.Anthropic, Category = LlmModelCategory.Advanced, InputPricePerMillionTokens = 1m },
            new { Id = TestLlmModels.OpenAI, Provider = LlmProvider.OpenAI, Category = LlmModelCategory.Balanced, InputPricePerMillionTokens = 1m },
        });
    }

    [Fact]
    public void Fails_when_the_catalog_is_empty()
    {
        var resolve = () => ResolveOptions([], withCatalog: false);

        resolve.Should().Throw<OptionsValidationException>().WithMessage("*at least one model*");
    }

    [Theory]
    [InlineData("LlmModels:Models:0:Id")]
    [InlineData("LlmModels:Models:0:ModelId")]
    [InlineData("LlmModels:Models:0:DisplayName")]
    public void Fails_when_a_required_value_of_a_model_is_missing(string key)
    {
        var resolve = () => ResolveOptions(new() { [key] = null });

        resolve.Should().Throw<OptionsValidationException>().WithMessage("*every model*");
    }

    [Fact]
    public void Fails_when_a_price_is_negative()
    {
        var resolve = () => ResolveOptions(new() { ["LlmModels:Models:0:OutputPricePerMillionTokens"] = "-1" });

        resolve.Should().Throw<OptionsValidationException>().WithMessage("*every model*");
    }

    [Fact]
    public void Fails_when_two_models_have_the_same_id()
    {
        var resolve = () => ResolveOptions(new() { ["LlmModels:Models:1:Id"] = TestLlmModels.Fast });

        resolve.Should().Throw<OptionsValidationException>().WithMessage("*unique*");
    }

    private static LlmModelCatalogOptions ResolveOptions(Dictionary<string, string?> overrides, bool withCatalog = true)
    {
        Dictionary<string, string?> settings = [];
        if (withCatalog)
        {
            TestLlmModels.AddSettings(settings);
        }

        foreach (var (key, value) in overrides)
        {
            settings[key] = value;
        }

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(settings).Build());
        services.AddLlmModelCatalog();
        using var provider = services.BuildServiceProvider();
        return provider.GetRequiredService<IOptions<LlmModelCatalogOptions>>().Value;
    }
}
