namespace Backend.Domain.Tenants;

/// <summary>The state of an invitation, derived from its dates.</summary>
public enum InvitationStatus : short
{
    /// <summary>Sent and still valid: its link can be used.</summary>
    Pending = 1,

    /// <summary>Used: the invited user joined the tenant.</summary>
    Accepted = 2,

    /// <summary>Withdrawn by an owner or an administrator before it was used.</summary>
    Revoked = 3,

    /// <summary>Not used before its expiry.</summary>
    Expired = 4,
}
