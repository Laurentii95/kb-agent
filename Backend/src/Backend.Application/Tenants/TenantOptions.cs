using System.ComponentModel.DataAnnotations;

namespace Backend.Application.Tenants;

/// <summary>The limits of the installation on the tenants of a user.</summary>
public sealed class TenantOptions
{
    public const string SectionName = "Tenants";

    public const int DefaultMaxOwnedTenantsPerUser = 5;

    public const int MaxOwnedTenantsPerUserLimit = 100;

    /// <summary>The number of tenants a user may own when creating another one; transferred ownerships are not refused.</summary>
    [Range(1, MaxOwnedTenantsPerUserLimit)]
    public int MaxOwnedTenantsPerUser { get; init; } = DefaultMaxOwnedTenantsPerUser;
}
