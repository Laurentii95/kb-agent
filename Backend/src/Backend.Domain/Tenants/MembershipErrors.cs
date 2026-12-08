using Backend.Domain.Common;

namespace Backend.Domain.Tenants;

/// <summary>The errors of the member management use cases.</summary>
public static class MembershipErrors
{
    public const string RoleFilterInvalidCode = "members.role_filter_invalid";

    public const string RoleInvalidCode = "members.role_invalid";

    /// <summary>Only the owners and the administrators of the tenant manage its members.</summary>
    public static readonly Error ManageForbidden = Error.Forbidden("members.manage_forbidden");

    /// <summary>The membership does not exist in the tenant.</summary>
    public static readonly Error NotFound = Error.NotFound("members.not_found");

    /// <summary>The owner is never changed or removed: the ownership is transferred instead.</summary>
    public static readonly Error OwnerUnchangeable = Error.Conflict("members.owner_unchangeable");

    /// <summary>Nobody changes their own role or removes themselves from the tenant.</summary>
    public static readonly Error OwnMembership = Error.Conflict("members.own_membership");

    /// <summary>Only the owner of the tenant transfers its ownership.</summary>
    public static readonly Error TransferForbidden = Error.Forbidden("members.transfer_forbidden");
}
