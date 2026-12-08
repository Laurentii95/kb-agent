using Backend.Domain.Common;

namespace Backend.Domain.Tenants;

/// <summary>The errors of the member management use cases.</summary>
public static class MembershipErrors
{
    public const string RoleFilterInvalidCode = "members.role_filter_invalid";

    /// <summary>Only the owners and the administrators of the tenant manage its members.</summary>
    public static readonly Error ManageForbidden = Error.Forbidden("members.manage_forbidden");
}
