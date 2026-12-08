using Backend.Domain.Tenants;

namespace Backend.Application.Accounts;

/// <summary>A tenant the current user is a member of, with the user's role there.</summary>
public sealed record UserTenant
{
    /// <summary>The identifier of the tenant.</summary>
    public required Guid TenantId { get; init; }

    /// <summary>The name of the tenant.</summary>
    public required string Name { get; init; }

    /// <summary>The role of the user in the tenant.</summary>
    public required TenantRole Role { get; init; }
}
