using Backend.Domain.Tenants;

namespace Backend.Application.Invitations.InspectInvitation;

/// <summary>What the invited user sees before accepting an invitation.</summary>
/// <param name="TenantName">The name of the tenant the user is invited to.</param>
/// <param name="Email">The invited address.</param>
/// <param name="Role">The role the user receives.</param>
/// <param name="ExpiresAt">When the invitation stops being valid.</param>
/// <param name="AccountExists">Whether the address already has an account; without one, accepting also creates it.</param>
public sealed record InvitationPreviewDto(
    string TenantName, string Email, TenantRole Role, DateTimeOffset ExpiresAt, bool AccountExists);
