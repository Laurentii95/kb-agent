using System.ComponentModel.DataAnnotations;

namespace Backend.Infrastructure.Identity;

/// <summary>The settings of two-factor authentication.</summary>
public sealed class TwoFactorOptions
{
    public const string SectionName = "TwoFactor";

    /// <summary>The name authenticator apps show next to the account.</summary>
    [Required]
    public string Issuer { get; init; } = default!;
}
