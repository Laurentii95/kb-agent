using Amazon.Runtime;
using Amazon.S3;
using Backend.Application.Common.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Backend.Infrastructure.ObjectStorage;

/// <summary>Registration of object storage, used by the API and the worker.</summary>
public static class ObjectStorageExtensions
{
    /// <summary>Registers the S3 object storage, with options validated at startup.</summary>
    /// <param name="services">The application services.</param>
    /// <returns>The same services, for chaining.</returns>
    public static IServiceCollection AddObjectStorage(this IServiceCollection services)
    {
        services.AddOptions<ObjectStorageOptions>()
            .BindConfiguration(ObjectStorageOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IAmazonS3>(provider => NewClient(provider.GetRequiredService<IOptions<ObjectStorageOptions>>().Value));
        services.AddSingleton<IObjectStorage, S3ObjectStorage>();
        return services;
    }

    /// <summary>Creates an S3 client that works with S3-compatible services, not only with Amazon S3.</summary>
    /// <param name="options">The service and the credentials to use.</param>
    /// <returns>The client, disposed by the caller.</returns>
    public static IAmazonS3 CreateClient(ObjectStorageOptions options) => NewClient(options);

    private static AmazonS3Client NewClient(ObjectStorageOptions options)
    {
        var config = new AmazonS3Config
        {
            ServiceURL = options.Endpoint,
            AuthenticationRegion = options.Region,
            ForcePathStyle = true,
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
        };
        return new AmazonS3Client(new BasicAWSCredentials(options.AccessKey, options.SecretKey), config);
    }
}
