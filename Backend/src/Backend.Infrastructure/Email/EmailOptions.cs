using System.ComponentModel.DataAnnotations;
using MailKit.Security;

namespace Backend.Infrastructure.Email;

/// <summary>The SMTP server emails are sent through, and the sender they come from.</summary>
public sealed class EmailOptions
{
    public const string SectionName = "Email";

    private const int MaxPort = 65535;

    /// <summary>The host name of the SMTP server.</summary>
    [Required]
    public string Host { get; init; } = default!;

    /// <summary>The port of the SMTP server.</summary>
    [Range(1, MaxPort)]
    public int Port { get; init; }

    /// <summary>How the connection to the SMTP server is encrypted.</summary>
    public SecureSocketOptions Security { get; init; } = SecureSocketOptions.StartTls;

    /// <summary>The user name for the SMTP server, if it requires authentication; set together with the password.</summary>
    public string? Username { get; init; }

    /// <summary>The password for the SMTP server, if it requires authentication; a secret.</summary>
    public string? Password { get; init; }

    /// <summary>The address emails are sent from.</summary>
    [Required, EmailAddress]
    public string FromAddress { get; init; } = default!;

    /// <summary>The name shown as sender.</summary>
    [Required]
    public string FromName { get; init; } = default!;

    /// <summary>The address every email is redirected to instead of its recipient; required in Staging, forbidden in Production.</summary>
    [EmailAddress]
    public string? OverrideRecipient { get; init; }
}
