namespace Backend.Domain.Tenants;

/// <summary>An invitation, sent by email, to join a tenant with a role; it can be accepted once, until it expires or is revoked.</summary>
public sealed class TenantInvitation
{
    public const int EmailMaxLength = 256;

    /// <summary>The length of the stored hash of the token, as hexadecimal text.</summary>
    public const int TokenHashLength = 64;

    private DateTimeOffset _expiresAt;
    private DateTimeOffset? _acceptedAt;
    private DateTimeOffset? _revokedAt;

    private TenantInvitation()
    {
    }

    public Guid Id { get; private set; }

    public Guid TenantId { get; private set; }

    /// <summary>The address the invitation was sent to; only the account of this address can accept it.</summary>
    public string Email { get; private set; } = string.Empty;

    /// <summary>The role the invited user receives in the tenant.</summary>
    public TenantRole Role { get; private set; }

    /// <summary>The hash of the token of the invitation link; the token itself is never stored.</summary>
    public string TokenHash { get; private set; } = string.Empty;

    /// <summary>The user who sent the invitation.</summary>
    public Guid InvitedBy { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get => _expiresAt; private set => _expiresAt = value; }

    public DateTimeOffset? AcceptedAt { get => _acceptedAt; private set => _acceptedAt = value; }

    public DateTimeOffset? RevokedAt { get => _revokedAt; private set => _revokedAt = value; }

    /// <summary>Creates a pending invitation with a new identifier.</summary>
    /// <param name="tenantId">The tenant the invited user joins.</param>
    /// <param name="email">The address the invitation is sent to.</param>
    /// <param name="role">The role the invited user receives; never the owner role.</param>
    /// <param name="tokenHash">The hash of the token of the invitation link.</param>
    /// <param name="invitedBy">The user who sends the invitation.</param>
    /// <param name="createdAt">The current time.</param>
    /// <param name="expiresAt">When the invitation stops being valid.</param>
    /// <returns>The new invitation.</returns>
    /// <exception cref="ArgumentException">The role is not one that can be invited.</exception>
    public static TenantInvitation Create(
        Guid tenantId,
        string email,
        TenantRole role,
        string tokenHash,
        Guid invitedBy,
        DateTimeOffset createdAt,
        DateTimeOffset expiresAt)
    {
        if (!IsInvitable(role))
        {
            throw new ArgumentException("Only the administrator and the member roles can be invited.", nameof(role));
        }

        return new TenantInvitation
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            Email = email,
            Role = role,
            TokenHash = tokenHash,
            InvitedBy = invitedBy,
            CreatedAt = createdAt,
            _expiresAt = expiresAt,
        };
    }

    /// <summary>Tells whether a role can be given with an invitation.</summary>
    /// <param name="role">The role.</param>
    /// <returns>Whether the role is the administrator or the member role.</returns>
    public static bool IsInvitableRole(TenantRole role) => IsInvitable(role);

    /// <summary>Returns the state of the invitation at a given time.</summary>
    /// <param name="now">The current time.</param>
    /// <returns>Accepted or revoked once it happened; otherwise expired after its expiry, pending before.</returns>
    public InvitationStatus StatusAt(DateTimeOffset now) => StatusOf(now);

    /// <summary>Marks the pending invitation as accepted.</summary>
    /// <param name="now">The current time.</param>
    /// <exception cref="InvalidOperationException">The invitation is not pending.</exception>
    public void Accept(DateTimeOffset now)
    {
        EnsurePending(now);
        _acceptedAt = now;
    }

    /// <summary>Marks the pending invitation as revoked, so its link stops working.</summary>
    /// <param name="now">The current time.</param>
    /// <exception cref="InvalidOperationException">The invitation is not pending.</exception>
    public void Revoke(DateTimeOffset now)
    {
        EnsurePending(now);
        _revokedAt = now;
    }

    private InvitationStatus StatusOf(DateTimeOffset now)
    {
        if (_acceptedAt is not null)
        {
            return InvitationStatus.Accepted;
        }

        if (_revokedAt is not null)
        {
            return InvitationStatus.Revoked;
        }

        return now < _expiresAt ? InvitationStatus.Pending : InvitationStatus.Expired;
    }

    private static bool IsInvitable(TenantRole role) => role is TenantRole.Admin or TenantRole.Member;

    private void EnsurePending(DateTimeOffset now)
    {
        if (StatusOf(now) != InvitationStatus.Pending)
        {
            throw new InvalidOperationException("Only a pending invitation can be accepted or revoked.");
        }
    }
}
