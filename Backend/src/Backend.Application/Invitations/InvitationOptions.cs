using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Invitations;

/// <summary>How long the invitations to join a tenant stay valid.</summary>
public sealed class InvitationOptions
{
    public const string SectionName = "Invitations";

    public const int DefaultExpiryDays = 7;

    public const int MaxExpiryDays = 90;

    /// <summary>The number of days an invitation can be accepted after it is sent.</summary>
    [Range(1, MaxExpiryDays)]
    public int ExpiryDays { get; init; } = DefaultExpiryDays;
}
