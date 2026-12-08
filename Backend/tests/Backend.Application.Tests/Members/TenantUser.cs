using Backend.Domain.Tenants;

namespace Backend.Application.Tests.Members;

/// <summary>A user with an account, in one of their tenants.</summary>
/// <param name="UserId">The user.</param>
/// <param name="Email">The email address of the account.</param>
/// <param name="TenantId">The tenant.</param>
/// <param name="Role">The role of the user in the tenant.</param>
/// <param name="MembershipId">The membership of the user in the tenant.</param>
public sealed record TenantUser(Guid UserId, string Email, Guid TenantId, TenantRole Role, Guid MembershipId);
