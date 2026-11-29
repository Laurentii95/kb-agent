using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Backend.Application.Common.Abstractions;
using Microsoft.Extensions.Options;

namespace Backend.Infrastructure.ObjectStorage;

/// <summary>Stores files in the configured bucket of an S3-compatible service.</summary>
public sealed class S3ObjectStorage : IObjectStorage
{
    private readonly IAmazonS3 _client;

    private readonly string _bucket;

    public S3ObjectStorage(IAmazonS3 client, IOptions<ObjectStorageOptions> options)
    {
        _client = client;
        _bucket = options.Value.Bucket;
    }

    public async Task PutAsync(string key, Stream content, string contentType, CancellationToken cancellationToken)
    {
        var request = new PutObjectRequest
        {
            BucketName = _bucket,
            Key = key,
            InputStream = content,
            ContentType = contentType,
            AutoCloseStream = false,
        };
        await _client.PutObjectAsync(request, cancellationToken);
    }

    public async Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _client.GetObjectAsync(_bucket, key, cancellationToken);
            return response.ResponseStream;
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task DeleteAsync(string key, CancellationToken cancellationToken) =>
        await _client.DeleteObjectAsync(_bucket, key, cancellationToken);
}
