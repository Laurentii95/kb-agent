namespace Backend.Domain.Tenants;

/// <summary>The role of a user in a tenant.</summary>
public enum TenantRole : short
{
    Owner = 1,
    Admin = 2,
    Member = 3,
}
