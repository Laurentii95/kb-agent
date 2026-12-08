using Backend.Domain.Tenants;

namespace Backend.Application.Invitations;

/// <summary>An invitation to join the active tenant, as its owners and administrators see it.</summary>
/// <param name="Id">The identifier of the invitation.</param>
/// <param name="Email">The address the invitation was sent to.</param>
/// <param name="Role">The role the invited user receives.</param>
/// <param name="Status">The state of the invitation now.</param>
/// <param name="CreatedAt">When the invitation was sent.</param>
/// <param name="ExpiresAt">When the invitation stops, or stopped, being valid.</param>
public sealed record InvitationDto(
    Guid Id, string Email, TenantRole Role, InvitationStatus Status, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt)
{
    /// <summary>Creates the DTO of an invitation.</summary>
    /// <param name="invitation">The invitation.</param>
    /// <param name="now">The current time, which gives its state.</param>
    /// <returns>The DTO.</returns>
    public static InvitationDto From(TenantInvitation invitation, DateTimeOffset now) =>
        new(invitation.Id, invitation.Email, invitation.Role, invitation.StatusAt(now), invitation.CreatedAt, invitation.ExpiresAt);
}
