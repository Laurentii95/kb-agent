using Backend.Domain.Tenants;

namespace Backend.Application.Members;

/// <summary>The rules shared by the member management use cases.</summary>
public static class MemberRules
{
    /// <summary>Tells whether a role of the active tenant manages its members.</summary>
    /// <param name="role">The role of the caller.</param>
    /// <returns>Whether the role is the owner or the administrator role.</returns>
    public static bool ManagesMembers(TenantRole role) => IsManagerRole(role);

    /// <summary>Tells whether the caller changes the role of a member and removes them.</summary>
    /// <param name="callerId">The caller.</param>
    /// <param name="callerRole">The role of the caller in the active tenant.</param>
    /// <param name="memberUserId">The user of the membership.</param>
    /// <param name="memberRole">The role of the member.</param>
    /// <returns>Whether the caller is an owner or an administrator, the member is not the owner and is not the caller.</returns>
    public static bool CanManage(Guid callerId, TenantRole callerRole, Guid memberUserId, TenantRole memberRole) =>
        IsManagerRole(callerRole) && memberRole != TenantRole.Owner && memberUserId != callerId;

    /// <summary>Tells whether the caller transfers the ownership of the tenant to a member.</summary>
    /// <param name="callerId">The caller.</param>
    /// <param name="callerRole">The role of the caller in the active tenant.</param>
    /// <param name="memberUserId">The user of the membership.</param>
    /// <returns>Whether the caller is the owner and the member is someone else.</returns>
    public static bool CanTransferOwnership(Guid callerId, TenantRole callerRole, Guid memberUserId) =>
        callerRole == TenantRole.Owner && memberUserId != callerId;

    private static bool IsManagerRole(TenantRole role) => role is TenantRole.Owner or TenantRole.Admin;
}
