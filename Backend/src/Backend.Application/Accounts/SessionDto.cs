using Backend.Domain.Accounts;
using Backend.Domain.Tenants;

namespace Backend.Application.Accounts;

/// <summary>The session of a signed-in user: who they are and the tenant they work in.</summary>
/// <param name="UserId">The identifier of the user.</param>
/// <param name="Email">The email address of the user.</param>
/// <param name="Language">The language of the user.</param>
/// <param name="Theme">The color theme of the user.</param>
/// <param name="TenantId">The active tenant.</param>
/// <param name="TenantName">The name of the active tenant.</param>
/// <param name="TenantRole">The role of the user in the active tenant.</param>
public sealed record SessionDto(
    Guid UserId, string Email, Language Language, Theme Theme, Guid TenantId, string TenantName, TenantRole TenantRole);
