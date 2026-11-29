using System.Net;
using System.Text;
using Amazon.S3;
using Backend.Infrastructure.ObjectStorage;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.AspNetCore.Hosting;
using Xunit;

namespace Backend.Testing;

/// <summary>A SeaweedFS server with an empty bucket, reached through its S3 API, shared by every test of a run.</summary>
public sealed class SeaweedFsFixture : IAsyncLifetime
{
    private const string Image = "chrislusf/seaweedfs:4.53";

    private const int S3ContainerPort = 8333;

    private const string ConfigPath = "/etc/seaweedfs/s3.json";

    private const string ReadinessPath = "/healthz";

    private const string Region = "us-east-1";

    private const string Bucket = "kb-agent-test-documents";

    private const string AccessKey = "kb-agent-test";

    private const string SecretKey = "kb-agent-test-secret";

    private const string Config = $$"""
        {
          "identities": [
            {
              "name": "kb-agent",
              "credentials": [{ "accessKey": "{{AccessKey}}", "secretKey": "{{SecretKey}}" }],
              "actions": ["Admin", "Read", "Write", "List", "Tagging"]
            }
          ]
        }
        """;

    private readonly IContainer _container = new ContainerBuilder(Image)
        .WithCommand("server", "-dir=/data", "-s3", $"-s3.port={S3ContainerPort}", $"-s3.config={ConfigPath}")
        .WithResourceMapping(Encoding.UTF8.GetBytes(Config), ConfigPath)
        .WithPortBinding(S3ContainerPort, assignRandomHostPort: true)
        .WithWaitStrategy(Wait.ForUnixContainer()
            .UntilHttpRequestIsSucceeded(request => request.ForPort(S3ContainerPort).ForPath(ReadinessPath)))
        .Build();

    /// <summary>The options that reach the bucket with valid credentials; set once the server has started.</summary>
    public ObjectStorageOptions Options { get; private set; } = default!;

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        var endpoint = new UriBuilder(Uri.UriSchemeHttp, _container.Hostname, _container.GetMappedPublicPort(S3ContainerPort)).Uri;
        Options = new ObjectStorageOptions
        {
            Endpoint = endpoint.ToString(),
            Region = Region,
            Bucket = Bucket,
            AccessKey = AccessKey,
            SecretKey = SecretKey,
        };

        using var client = CreateClient();
        await client.PutBucketAsync(Bucket);
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();

    /// <summary>Creates an S3 client on the server, to check what the code under test stored.</summary>
    /// <returns>The client, disposed by the caller.</returns>
    public IAmazonS3 CreateClient() => ObjectStorageExtensions.CreateClient(Options);

    /// <summary>Points the object storage configured by a set of settings to the bucket.</summary>
    /// <param name="settings">The settings of the host under test.</param>
    public void AddSettings(IDictionary<string, string?> settings)
    {
        foreach (var (key, value) in Settings())
        {
            settings[key] = value;
        }
    }

    /// <summary>Points the object storage of a host under test to the bucket.</summary>
    /// <param name="builder">The builder of the host under test.</param>
    public void ConfigureHost(IWebHostBuilder builder)
    {
        foreach (var (key, value) in Settings())
        {
            builder.UseSetting(key, value);
        }
    }

    /// <summary>Reads the file stored under a key of the bucket.</summary>
    /// <param name="key">The key of the file.</param>
    /// <returns>The content of the file, or <see langword="null"/> when no file is stored under the key.</returns>
    public async Task<byte[]?> ReadFileAsync(string key)
    {
        using var client = ObjectStorageExtensions.CreateClient(Options);
        try
        {
            using var response = await client.GetObjectAsync(Bucket, key, TestContext.Current.CancellationToken);
            using var content = new MemoryStream();
            await response.ResponseStream.CopyToAsync(content, TestContext.Current.CancellationToken);
            return content.ToArray();
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    private Dictionary<string, string> Settings() => new()
    {
        [$"{ObjectStorageOptions.SectionName}:{nameof(ObjectStorageOptions.Endpoint)}"] = Options.Endpoint,
        [$"{ObjectStorageOptions.SectionName}:{nameof(ObjectStorageOptions.Region)}"] = Options.Region,
        [$"{ObjectStorageOptions.SectionName}:{nameof(ObjectStorageOptions.Bucket)}"] = Options.Bucket,
        [$"{ObjectStorageOptions.SectionName}:{nameof(ObjectStorageOptions.AccessKey)}"] = Options.AccessKey,
        [$"{ObjectStorageOptions.SectionName}:{nameof(ObjectStorageOptions.SecretKey)}"] = Options.SecretKey,
    };
}
