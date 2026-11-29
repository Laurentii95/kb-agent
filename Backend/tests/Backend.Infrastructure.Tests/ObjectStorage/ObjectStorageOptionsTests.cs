using AwesomeAssertions;
using Backend.Infrastructure.ObjectStorage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace Backend.Infrastructure.Tests.ObjectStorage;

public sealed class ObjectStorageOptionsTests
{
    [Fact]
    public void Accepts_a_complete_configuration()
    {
        var options = ResolveOptions([]);

        options.Should().BeEquivalentTo(new { Endpoint = "http://s3.kb-agent.test:8333", Bucket = "kb-agent-test-documents" });
    }

    [Theory]
    [InlineData("ObjectStorage:Endpoint")]
    [InlineData("ObjectStorage:Region")]
    [InlineData("ObjectStorage:Bucket")]
    [InlineData("ObjectStorage:AccessKey")]
    [InlineData("ObjectStorage:SecretKey")]
    public void Fails_when_a_required_value_is_missing(string key)
    {
        var resolve = () => ResolveOptions(new() { [key] = null });

        resolve.Should().Throw<OptionsValidationException>();
    }

    [Fact]
    public void Fails_when_the_endpoint_is_not_a_url()
    {
        var resolve = () => ResolveOptions(new() { ["ObjectStorage:Endpoint"] = "s3.kb-agent.test" });

        resolve.Should().Throw<OptionsValidationException>().WithMessage("*Endpoint*");
    }

    private static ObjectStorageOptions ResolveOptions(Dictionary<string, string?> overrides)
    {
        Dictionary<string, string?> settings = new()
        {
            ["ObjectStorage:Endpoint"] = "http://s3.kb-agent.test:8333",
            ["ObjectStorage:Region"] = "us-east-1",
            ["ObjectStorage:Bucket"] = "kb-agent-test-documents",
            ["ObjectStorage:AccessKey"] = "kb-agent-test",
            ["ObjectStorage:SecretKey"] = "kb-agent-test-secret",
        };
        foreach (var (key, value) in overrides)
        {
            settings[key] = value;
        }

        var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(settings).Build())
            .AddObjectStorage()
            .BuildServiceProvider();
        return services.GetRequiredService<IOptions<ObjectStorageOptions>>().Value;
    }
}
