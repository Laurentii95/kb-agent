using System.Text;
using Amazon.S3;
using AwesomeAssertions;
using Backend.Infrastructure.ObjectStorage;
using Backend.Testing;
using Microsoft.Extensions.Options;
using Xunit;

namespace Backend.Infrastructure.Tests.ObjectStorage;

public sealed class S3ObjectStorageTests : IDisposable
{
    private const string ContentType = "application/pdf";

    private readonly SeaweedFsFixture _seaweedFs;

    private readonly IAmazonS3 _client;

    public S3ObjectStorageTests(SeaweedFsFixture seaweedFs)
    {
        _seaweedFs = seaweedFs;
        _client = seaweedFs.CreateClient();
    }

    [Fact]
    public async Task Reads_back_the_stored_file()
    {
        var key = UniqueKey();

        await PutAsync(key, "first version");

        (await ReadAsync(key)).Should().Be("first version");
    }

    [Fact]
    public async Task Stores_the_content_type_of_the_file()
    {
        var key = UniqueKey();

        await PutAsync(key, "content");

        var metadata = await _client.GetObjectMetadataAsync(_seaweedFs.Options.Bucket, key, TestContext.Current.CancellationToken);
        metadata.Headers.ContentType.Should().Be(ContentType);
    }

    [Fact]
    public async Task Replaces_the_file_stored_under_the_same_key()
    {
        var key = UniqueKey();
        await PutAsync(key, "first version");

        await PutAsync(key, "second version");

        (await ReadAsync(key)).Should().Be("second version");
    }

    [Fact]
    public async Task Leaves_the_content_stream_open()
    {
        using var content = new MemoryStream(Encoding.UTF8.GetBytes("content"));

        await CreateStorage().PutAsync(UniqueKey(), content, ContentType, TestContext.Current.CancellationToken);

        content.CanRead.Should().BeTrue();
    }

    [Fact]
    public async Task Returns_null_when_no_file_is_stored_under_the_key()
    {
        var stream = await CreateStorage().OpenReadAsync(UniqueKey(), TestContext.Current.CancellationToken);

        stream.Should().BeNull();
    }

    [Fact]
    public async Task Deletes_the_stored_file()
    {
        var key = UniqueKey();
        await PutAsync(key, "content");

        await CreateStorage().DeleteAsync(key, TestContext.Current.CancellationToken);

        (await CreateStorage().OpenReadAsync(key, TestContext.Current.CancellationToken)).Should().BeNull();
    }

    [Fact]
    public async Task Succeeds_when_deleting_a_key_without_a_file()
    {
        var delete = () => CreateStorage().DeleteAsync(UniqueKey(), TestContext.Current.CancellationToken);

        await delete.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Fails_when_the_credentials_are_wrong()
    {
        var options = _seaweedFs.Options;
        var wrong = new ObjectStorageOptions
        {
            Endpoint = options.Endpoint,
            Region = options.Region,
            Bucket = options.Bucket,
            AccessKey = options.AccessKey,
            SecretKey = "wrong-secret",
        };
        using var client = ObjectStorageExtensions.CreateClient(wrong);
        var storage = new S3ObjectStorage(client, Options.Create(wrong));
        using var content = new MemoryStream(Encoding.UTF8.GetBytes("content"));

        var put = () => storage.PutAsync(UniqueKey(), content, ContentType, TestContext.Current.CancellationToken);

        await put.Should().ThrowAsync<AmazonS3Exception>();
    }

    public void Dispose() => _client.Dispose();

    private static string UniqueKey() => $"tests/{Guid.CreateVersion7()}";

    private S3ObjectStorage CreateStorage() => new(_client, Options.Create(_seaweedFs.Options));

    private async Task PutAsync(string key, string text)
    {
        using var content = new MemoryStream(Encoding.UTF8.GetBytes(text));
        await CreateStorage().PutAsync(key, content, ContentType, TestContext.Current.CancellationToken);
    }

    private async Task<string> ReadAsync(string key)
    {
        await using var stream = await CreateStorage().OpenReadAsync(key, TestContext.Current.CancellationToken)
            ?? throw new InvalidOperationException($"No file is stored under {key}.");
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync(TestContext.Current.CancellationToken);
    }
}
