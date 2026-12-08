using Backend.Domain.Common;
using Backend.Domain.Tenants;
using MediatR;

namespace Backend.Application.Members.ChangeMemberRole;

/// <summary>Changes the role of a member of the active tenant.</summary>
/// <param name="MembershipId">The membership.</param>
/// <param name="Role">The new role: administrator or member.</param>
public sealed record ChangeMemberRoleCommand(Guid MembershipId, TenantRole Role) : IRequest<Result>;
