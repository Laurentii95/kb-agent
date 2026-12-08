using Backend.Domain.Tenants;

namespace Backend.Application.Members;

/// <summary>A member of the active tenant, as its owners and administrators see it, with what the caller can do on it.</summary>
/// <param name="Id">The identifier of the membership.</param>
/// <param name="Email">The email address of the account of the member.</param>
/// <param name="Role">The role of the member in the tenant.</param>
/// <param name="JoinedAt">When the member joined the tenant.</param>
/// <param name="CanChangeRole">Whether the caller changes the role of the member.</param>
/// <param name="CanRemove">Whether the caller removes the member from the tenant.</param>
/// <param name="CanTransferOwnership">Whether the caller transfers the ownership of the tenant to the member.</param>
/// <param name="CanChangeLlmAccess">Whether the caller changes the models the member can use and their usage limit.</param>
public sealed record MemberDto(
    Guid Id,
    string Email,
    TenantRole Role,
    DateTimeOffset JoinedAt,
    bool CanChangeRole,
    bool CanRemove,
    bool CanTransferOwnership,
    bool CanChangeLlmAccess)
{
    /// <summary>Creates the DTO of a member, as a caller sees it.</summary>
    /// <param name="member">The member.</param>
    /// <param name="callerId">The caller.</param>
    /// <param name="callerRole">The role of the caller in the active tenant.</param>
    /// <returns>The DTO.</returns>
    public static MemberDto From(TenantMember member, Guid callerId, TenantRole callerRole)
    {
        var canManage = MemberRules.CanManage(callerId, callerRole, member.UserId, member.Role);
        return new MemberDto(
            member.Id,
            member.Email,
            member.Role,
            member.JoinedAt,
            canManage,
            canManage,
            MemberRules.CanTransferOwnership(callerId, callerRole, member.UserId),
            canManage);
    }
}
