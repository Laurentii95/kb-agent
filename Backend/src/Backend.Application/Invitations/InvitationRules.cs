using System.Linq.Expressions;
using Backend.Domain.Tenants;
using FluentValidation;

namespace Backend.Application.Invitations;

/// <summary>The rules shared by the invitation use cases.</summary>
public static class InvitationRules
{
    /// <summary>Tells whether a role of the active tenant invites users and manages the invitations.</summary>
    /// <param name="role">The role of the caller.</param>
    /// <returns>Whether the role is the owner or the administrator role.</returns>
    public static bool ManagesInvitations(TenantRole role) => role is TenantRole.Owner or TenantRole.Admin;

    /// <summary>Returns the form of an email address the invitations are stored and compared with.</summary>
    /// <param name="email">The address, as entered.</param>
    /// <returns>The address in lower case.</returns>
    public static string NormalizeEmail(string email) => email.ToLowerInvariant();

    /// <summary>Selects the invitations still pending at a given time: neither accepted, revoked nor expired.</summary>
    /// <param name="now">The current time.</param>
    /// <returns>The condition, for database queries.</returns>
    public static Expression<Func<TenantInvitation, bool>> PendingAt(DateTimeOffset now) =>
        invitation => invitation.AcceptedAt == null && invitation.RevokedAt == null && invitation.ExpiresAt > now;

    /// <summary>Requires a role that can be given with an invitation.</summary>
    /// <param name="rule">The rule of the role property.</param>
    /// <typeparam name="T">The validated command.</typeparam>
    /// <returns>The rule, for chaining.</returns>
    public static IRuleBuilderOptions<T, TenantRole> InvitableRole<T>(this IRuleBuilder<T, TenantRole> rule) =>
        rule.Must(TenantInvitation.IsInvitableRole).WithErrorCode(InvitationErrors.RoleInvalidCode);
}
