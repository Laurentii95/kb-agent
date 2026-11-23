using System.ComponentModel.DataAnnotations;

namespace Backend.Infrastructure.DataProtection;

/// <summary>The certificates that encrypt the Data Protection keys stored in the database, in PEM form.</summary>
public sealed class DataProtectionCertificateOptions
{
    public const string SectionName = "DataProtection";

    /// <summary>The certificate that encrypts new keys and decrypts existing ones.</summary>
    [Required]
    public string CertificatePem { get; init; } = default!;

    /// <summary>The private key of the current certificate.</summary>
    [Required]
    public string PrivateKeyPem { get; init; } = default!;

    /// <summary>During a rotation, the previous certificate, used only to decrypt the keys it encrypted.</summary>
    public string? PreviousCertificatePem { get; init; }

    /// <summary>During a rotation, the private key of the previous certificate.</summary>
    public string? PreviousPrivateKeyPem { get; init; }
}
