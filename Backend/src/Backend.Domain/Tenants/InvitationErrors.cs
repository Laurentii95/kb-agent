using Backend.Domain.Common;

namespace Backend.Domain.Tenants;

/// <summary>The errors of the invitation use cases.</summary>
public static class InvitationErrors
{
    public const string RoleInvalidCode = "invitations.role_invalid";

    public const string StatusInvalidCode = "invitations.status_invalid";

    /// <summary>Only the owners and the administrators of the tenant invite users and manage the invitations.</summary>
    public static readonly Error ManageForbidden = Error.Forbidden("invitations.manage_forbidden");

    /// <summary>The invitation does not exist in the tenant.</summary>
    public static readonly Error NotFound = Error.NotFound("invitations.not_found");

    /// <summary>The invitation was already accepted, revoked or expired.</summary>
    public static readonly Error NotPending = Error.Conflict("invitations.not_pending");

    /// <summary>The address already belongs to a member of the tenant.</summary>
    public static readonly Error AlreadyMember = Error.Conflict("invitations.already_member");

    /// <summary>The address already has a pending invitation to the tenant.</summary>
    public static readonly Error AlreadyInvited = Error.Conflict("invitations.already_invited");

    /// <summary>The invitation link is wrong, already used, revoked or expired: the caller is never told which.</summary>
    public static readonly Error LinkInvalid = Error.Failure("invitations.link_invalid");
}
