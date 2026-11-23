using System.Security.Cryptography.X509Certificates;
using Backend.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Backend.Infrastructure.DataProtection;

/// <summary>Registration of the Data Protection key ring shared by every backend process.</summary>
public static class DataProtectionExtensions
{
    /// <summary>The application name shared by every process, so they all use the same key ring.</summary>
    public const string ApplicationName = "kb-agent";

    /// <summary>
    /// Stores the Data Protection keys in the application database, encrypted with the configured certificate;
    /// startup fails when the certificate is missing.
    /// </summary>
    /// <param name="builder">The host builder of the process.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static IHostApplicationBuilder AddDataProtectionKeys(this IHostApplicationBuilder builder)
    {
        builder.Services.AddOptions<DataProtectionCertificateOptions>()
            .BindConfiguration(DataProtectionCertificateOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate(
                options => options.PreviousCertificatePem is null == options.PreviousPrivateKeyPem is null,
                $"{DataProtectionCertificateOptions.SectionName}: the previous certificate and its private key are set together.")
            .ValidateOnStart();

        var dataProtection = builder.Services.AddDataProtection()
            .SetApplicationName(ApplicationName)
            .PersistKeysToDbContext<AppDbContext>();

        var options = builder.Configuration.GetSection(DataProtectionCertificateOptions.SectionName).Get<DataProtectionCertificateOptions>();
        if (options is { CertificatePem: { } certificatePem, PrivateKeyPem: { } privateKeyPem })
        {
            var current = X509Certificate2.CreateFromPem(certificatePem, privateKeyPem);
            dataProtection.ProtectKeysWithCertificate(current)
                .UnprotectKeysWithAnyCertificate([current, .. PreviousCertificate(options)]);
        }

        return builder;
    }

    private static X509Certificate2[] PreviousCertificate(DataProtectionCertificateOptions options) =>
        options is { PreviousCertificatePem: { } previous, PreviousPrivateKeyPem: { } previousKey }
            ? [X509Certificate2.CreateFromPem(previous, previousKey)]
            : [];
}
