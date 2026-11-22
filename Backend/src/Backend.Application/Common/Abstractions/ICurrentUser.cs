using Backend.Domain.Tenants;

namespace Backend.Application.Common.Abstractions;

/// <summary>The authenticated caller and the tenant they are working in.</summary>
public interface ICurrentUser
{
    /// <summary>The identifier of the user, or <see langword="null"/> when the caller is not authenticated.</summary>
    public Guid? UserId { get; }

    /// <summary>The active tenant, or <see langword="null"/> when no tenant is active; no tenant data is visible then.</summary>
    public Guid? TenantId { get; }

    /// <summary>The role of the user in the active tenant, or <see langword="null"/> when no tenant is active.</summary>
    public TenantRole? TenantRole { get; }
}
