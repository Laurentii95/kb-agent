using Backend.Domain.Accounts;

namespace Backend.Application.Accounts;

/// <summary>The session of a signed-in user: who they are and the tenant they work in.</summary>
/// <param name="UserId">The identifier of the user.</param>
/// <param name="Email">The email address of the user.</param>
/// <param name="Language">The language of the user.</param>
/// <param name="Theme">The color theme of the user.</param>
/// <param name="Tenant">The active tenant, or <see langword="null"/> when the user belongs to no tenant.</param>
public sealed record SessionDto(Guid UserId, string Email, Language Language, Theme Theme, ActiveTenantDto? Tenant);
