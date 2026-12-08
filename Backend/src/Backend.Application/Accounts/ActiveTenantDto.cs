using Backend.Domain.Tenants;

namespace Backend.Application.Accounts;

/// <summary>The tenant a session works in, with the role of the user there.</summary>
/// <param name="Id">The identifier of the tenant.</param>
/// <param name="Name">The name of the tenant.</param>
/// <param name="Role">The role of the user in the tenant.</param>
public sealed record ActiveTenantDto(Guid Id, string Name, TenantRole Role);
