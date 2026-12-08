using Backend.Domain.Common;
using Backend.Domain.Tenants;
using FluentValidation;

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

    /// <summary>Tells why a caller who manages the members cannot change or remove a member, if they cannot.</summary>
    /// <param name="callerId">The caller, an owner or an administrator.</param>
    /// <param name="membership">The membership to change or remove.</param>
    /// <returns>The error when the member is the owner or the caller; <see langword="null"/> when the change is allowed.</returns>
    public static Error? FindManageError(Guid callerId, Membership membership) =>
        membership.Role == TenantRole.Owner ? MembershipErrors.OwnerUnchangeable
        : membership.UserId == callerId ? MembershipErrors.OwnMembership
        : null;

    /// <summary>Requires a role that can be given by changing the role of a member.</summary>
    /// <param name="rule">The rule of the role property.</param>
    /// <typeparam name="T">The validated command.</typeparam>
    /// <returns>The rule, for chaining.</returns>
    public static IRuleBuilderOptions<T, TenantRole> AssignableRole<T>(this IRuleBuilder<T, TenantRole> rule) =>
        rule.Must(Membership.IsAssignableRole).WithErrorCode(MembershipErrors.RoleInvalidCode);

    private static bool IsManagerRole(TenantRole role) => role is TenantRole.Owner or TenantRole.Admin;
}
