using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Backend.Testing;

/// <summary>A self-signed certificate in PEM form, created in memory for a test.</summary>
/// <param name="CertificatePem">The certificate.</param>
/// <param name="PrivateKeyPem">Its private key.</param>
public sealed record TestCertificate(string CertificatePem, string PrivateKeyPem)
{
    private const int KeySize = 2048;

    /// <summary>Creates a new self-signed certificate.</summary>
    /// <returns>The certificate and its private key.</returns>
    public static TestCertificate Create()
    {
        using var key = RSA.Create(KeySize);
        var request = new CertificateRequest("CN=kb-agent tests", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var notBefore = DateTimeOffset.UnixEpoch;
        using var certificate = request.CreateSelfSigned(notBefore, notBefore.AddYears(100));
        return new TestCertificate(certificate.ExportCertificatePem(), key.ExportPkcs8PrivateKeyPem());
    }
}
