using AwesomeAssertions;
using Backend.Infrastructure.Embeddings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace Backend.Infrastructure.Tests.Embeddings;

public sealed class EmbeddingsOptionsTests
{
    [Fact]
    public void Accepts_a_complete_configuration()
    {
        var options = ResolveOptions([]);

        options.Should().BeEquivalentTo(new { Endpoint = "http://embeddings.kb-agent.test:8080", Model = "BAAI/bge-m3", MaxBatchSize = 32 });
    }

    [Theory]
    [InlineData("Embeddings:Endpoint")]
    [InlineData("Embeddings:Model")]
    public void Fails_when_a_required_value_is_missing(string key)
    {
        var resolve = () => ResolveOptions(new() { [key] = null });

        resolve.Should().Throw<OptionsValidationException>();
    }

    [Fact]
    public void Fails_when_the_endpoint_is_not_a_url()
    {
        var resolve = () => ResolveOptions(new() { ["Embeddings:Endpoint"] = "embeddings.kb-agent.test" });

        resolve.Should().Throw<OptionsValidationException>().WithMessage("*Endpoint*");
    }

    [Theory]
    [InlineData("0")]
    [InlineData("513")]
    public void Fails_when_the_batch_size_is_out_of_range(string maxBatchSize)
    {
        var resolve = () => ResolveOptions(new() { ["Embeddings:MaxBatchSize"] = maxBatchSize });

        resolve.Should().Throw<OptionsValidationException>().WithMessage("*MaxBatchSize*");
    }

    [Theory]
    [InlineData("00:00:00")]
    [InlineData("00:10:01")]
    public void Fails_when_the_timeout_is_out_of_range(string timeout)
    {
        var resolve = () => ResolveOptions(new() { ["Embeddings:Timeout"] = timeout });

        resolve.Should().Throw<OptionsValidationException>().WithMessage("*Timeout*");
    }

    private static EmbeddingsOptions ResolveOptions(Dictionary<string, string?> overrides)
    {
        Dictionary<string, string?> settings = new()
        {
            ["Embeddings:Endpoint"] = "http://embeddings.kb-agent.test:8080",
            ["Embeddings:Model"] = "BAAI/bge-m3",
            ["Embeddings:MaxBatchSize"] = "32",
            ["Embeddings:Timeout"] = "00:01:00",
        };
        foreach (var (key, value) in overrides)
        {
            settings[key] = value;
        }

        var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(settings).Build())
            .AddEmbeddings()
            .BuildServiceProvider();
        return services.GetRequiredService<IOptions<EmbeddingsOptions>>().Value;
    }
}
